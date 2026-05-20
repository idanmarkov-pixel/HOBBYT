using IdanMarkovApp.Model;
using Plugin.LocalNotification;

namespace IdanMarkovApp.Service
{
    public class NotificationService : INotificationService
    {
        private const int WeeklyDigestId = 999999;

        private static readonly Dictionary<string, DayOfWeek> DayMap = new()
        {
            { "Sun", DayOfWeek.Sunday },
            { "Mon", DayOfWeek.Monday },
            { "Tue", DayOfWeek.Tuesday },
            { "Wed", DayOfWeek.Wednesday },
            { "Thu", DayOfWeek.Thursday },
            { "Fri", DayOfWeek.Friday },
            { "Sat", DayOfWeek.Saturday }
        };

        public async Task RequestPermissionAsync()
        {
            await LocalNotificationCenter.Current.RequestNotificationPermission();
        }

        public async Task ScheduleForHobbyAsync(Hobby hobby)
        {
            if (!Preferences.Get("notifications_enabled", false)) return;

            // Cancel existing first so we don't stack duplicates on edit
            await CancelForHobbyAsync(hobby);

            var days = ParseDays(hobby.ScheduleDays);
            var times = ParseTimes(hobby.ScheduleTime);
            if (days.Count == 0 || times.Count == 0) return;

            int leadMinutes = hobby.NotifyMinutesBefore >= 0
                ? hobby.NotifyMinutesBefore
                : Preferences.Get("global_lead_minutes", 15);

            var lead = TimeSpan.FromMinutes(leadMinutes);
            int baseId = GetBaseId(hobby.Id);

            for (int d = 0; d < days.Count; d++)
            {
                for (int t = 0; t < times.Count; t++)
                {
                    var notifyAt = NextWeeklyOccurrence(days[d], times[t], lead);
                    var request = new NotificationRequest
                    {
                        NotificationId = baseId + d * 10 + t,
                        Title = $"{CategoryEmoji(hobby.Category)} Time for {hobby.Name}!",
                        Description = leadMinutes > 0
                            ? $"Your {hobby.GoalDurationMinutes}-min session starts in {leadMinutes} min — keep the streak alive!"
                            : $"Your {hobby.GoalDurationMinutes}-min session is starting now — let's go!",
                        Schedule = new NotificationRequestSchedule
                        {
                            NotifyTime = notifyAt,
                            RepeatType = NotificationRepeat.Weekly
                        }
                    };
                    await LocalNotificationCenter.Current.Show(request);
                }
            }
        }

        public Task CancelForHobbyAsync(Hobby hobby)
        {
            int baseId = GetBaseId(hobby.Id);
            // Cancel all 70 possible slots (7 days × 10 times) for this hobby
            for (int i = 0; i < 70; i++)
                LocalNotificationCenter.Current.Cancel(baseId + i);
            return Task.CompletedTask;
        }

        public async Task ScheduleWeeklyDigestAsync(bool enable)
        {
            if (!enable)
            {
                LocalNotificationCenter.Current.Cancel(WeeklyDigestId);
                return;
            }

            var nextSunday = NextWeeklyOccurrence(DayOfWeek.Sunday, new TimeSpan(20, 0, 0), TimeSpan.Zero);
            var request = new NotificationRequest
            {
                NotificationId = WeeklyDigestId,
                Title = "Your weekly HOBBYT recap",
                Description = "How did your hobbies go this week? Tap to check your progress!",
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = nextSunday,
                    RepeatType = NotificationRepeat.Weekly
                }
            };
            await LocalNotificationCenter.Current.Show(request);
        }

        // ── helpers ──────────────────────────────────────────────────────────

        private static string CategoryEmoji(string? category) => category switch
        {
            "Sports"     => "🏃",
            "Music"      => "🎵",
            "Art"        => "🎨",
            "Technology" => "💻",
            "Learning"   => "📚",
            "Wellness"   => "🧘",
            "Social"     => "👋",
            _            => "⭐"
        };

        private static int GetBaseId(string hobbyId) =>
            (Math.Abs(hobbyId.GetHashCode()) % 10000) * 100;

        private static List<DayOfWeek> ParseDays(string? scheduleDays)
        {
            if (string.IsNullOrEmpty(scheduleDays)) return [];
            return scheduleDays.Split(',')
                .Where(d => DayMap.ContainsKey(d.Trim()))
                .Select(d => DayMap[d.Trim()])
                .ToList();
        }

        private static List<TimeSpan> ParseTimes(string? scheduleTimes)
        {
            if (string.IsNullOrEmpty(scheduleTimes)) return [];
            var result = new List<TimeSpan>();
            foreach (var t in scheduleTimes.Split(','))
            {
                if (TimeSpan.TryParseExact(t.Trim(), @"hh\:mm", null, out var ts))
                    result.Add(ts);
            }
            return result;
        }

        /// <summary>Returns the next DateTime that falls on <paramref name="targetDay"/>
        /// at (<paramref name="sessionTime"/> - <paramref name="lead"/>).</summary>
        private static DateTime NextWeeklyOccurrence(DayOfWeek targetDay, TimeSpan sessionTime, TimeSpan lead)
        {
            var fireTime = sessionTime - lead;
            // Handle lead pushing time into previous day
            int dayOffset = 0;
            if (fireTime < TimeSpan.Zero)
            {
                fireTime += TimeSpan.FromDays(1);
                dayOffset = -1;
            }

            var now = DateTime.Now;
            // Find how many days until the target fire day
            var fireDayOfWeek = (DayOfWeek)(((int)targetDay + dayOffset + 7) % 7);
            int daysUntil = ((int)fireDayOfWeek - (int)now.DayOfWeek + 7) % 7;

            var candidate = now.Date.AddDays(daysUntil) + fireTime;
            if (candidate <= now)
                candidate = candidate.AddDays(7);

            return candidate;
        }
    }
}
