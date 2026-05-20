using IdanMarkovApp.Model;

namespace IdanMarkovApp.ViewModels
{
    public class HobbyStatsItemViewModel
    {
        public string HobbyName { get; }
        public int TotalSessions { get; }
        public string TotalTimeDisplay { get; }
        public int CurrentStreak { get; }
        public int BestStreak { get; }
        public List<DotDay> WeekDots { get; } // last 7 days, oldest → newest
        public string CompletionDisplay { get; } // e.g. "8/12 · 67%"
        public bool HasSchedule { get; }

        private static readonly Dictionary<string, DayOfWeek> DayMap = new()
        {
            { "Sun", DayOfWeek.Sunday }, { "Mon", DayOfWeek.Monday },
            { "Tue", DayOfWeek.Tuesday }, { "Wed", DayOfWeek.Wednesday },
            { "Thu", DayOfWeek.Thursday }, { "Fri", DayOfWeek.Friday },
            { "Sat", DayOfWeek.Saturday }
        };

        public HobbyStatsItemViewModel(Hobby hobby, List<HobbySession> sessions)
        {
            HobbyName = hobby.Name;
            TotalSessions = sessions.Count;

            int totalMin = sessions.Sum(s => s.DurationMinutes);
            TotalTimeDisplay = totalMin >= 60
                ? $"{totalMin / 60}h {totalMin % 60}m"
                : $"{totalMin} min";

            // Use TryParseExact so a single malformed date never crashes the stats page
            var dates = sessions
                .Select(s =>
                {
                    if (DateTime.TryParseExact(s.Date, "yyyy-MM-dd",
                            System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out var dt))
                        return (DateTime?)dt.Date;
                    return null;
                })
                .Where(d => d.HasValue)
                .Select(d => d!.Value)
                .ToList();

            CurrentStreak = ComputeCurrentStreak(dates);
            BestStreak = ComputeBestStreak(dates);
            WeekDots = BuildWeekDots(dates);
            (CompletionDisplay, HasSchedule) = ComputeCompletion(hobby, sessions);
        }

        // ── streak helpers ────────────────────────────────────────────────────

        private static int ComputeCurrentStreak(List<DateTime> dates)
        {
            var sorted = dates.Distinct().OrderByDescending(d => d).ToList();
            if (sorted.Count == 0) return 0;

            // Streak must start from today or yesterday
            if (sorted[0] != DateTime.Today && sorted[0] != DateTime.Today.AddDays(-1))
                return 0;

            int streak = 1;
            for (int i = 1; i < sorted.Count; i++)
            {
                if (sorted[i] == sorted[i - 1].AddDays(-1)) streak++;
                else break;
            }
            return streak;
        }

        private static int ComputeBestStreak(List<DateTime> dates)
        {
            var sorted = dates.Distinct().OrderBy(d => d).ToList();
            if (sorted.Count == 0) return 0;

            int best = 1, current = 1;
            for (int i = 1; i < sorted.Count; i++)
            {
                if (sorted[i] == sorted[i - 1].AddDays(1))
                {
                    current++;
                    if (current > best) best = current;
                }
                else current = 1;
            }
            return best;
        }

        private static (string display, bool hasSchedule) ComputeCompletion(Hobby hobby, List<HobbySession> sessions)
        {
            if (string.IsNullOrEmpty(hobby.ScheduleDays)) return (string.Empty, false);

            var scheduledDows = hobby.ScheduleDays.Split(',')
                .Select(d => d.Trim())
                .Where(d => DayMap.ContainsKey(d))
                .Select(d => DayMap[d])
                .ToHashSet();

            if (scheduledDows.Count == 0) return (string.Empty, false);

            // Count scheduled occurrences this month up to today
            var firstOfMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            int scheduledCount = 0;
            for (var d = firstOfMonth; d <= DateTime.Today; d = d.AddDays(1))
                if (scheduledDows.Contains(d.DayOfWeek)) scheduledCount++;

            if (scheduledCount == 0) return (string.Empty, false);

            var thisMonth = DateTime.Today.ToString("yyyy-MM");
            int doneSessions = sessions.Count(s => s.Date.StartsWith(thisMonth));
            int pct = Math.Min(100, (int)Math.Round(doneSessions * 100.0 / scheduledCount));
            return ($"{doneSessions}/{scheduledCount} this month · {pct}%", true);
        }

        private static List<DotDay> BuildWeekDots(List<DateTime> dates)
        {
            var dateSet = dates.Select(d => d.Date).ToHashSet();
            var dots = new List<DotDay>();
            for (int i = 6; i >= 0; i--)
            {
                var day = DateTime.Today.AddDays(-i);
                bool has = dateSet.Contains(day);
                dots.Add(new DotDay
                {
                    DayLabel = day.ToString("ddd")[..2],  // "Mo", "Tu", ...
                    HasSession = has,
                    DotColor = has ? Color.FromArgb("#C6426E") : Color.FromArgb("#252540")
                });
            }
            return dots;
        }
    }
}
