using CommunityToolkit.Mvvm.ComponentModel;
using IdanMarkovApp.Helper;
using IdanMarkovApp.Model;

namespace IdanMarkovApp.ViewModels
{
    public partial class HobbyItemViewModel : ObservableObject
    {
        public Hobby Hobby { get; }

        [ObservableProperty]
        private bool _isCheckedInToday;

        [ObservableProperty]
        private bool _isCheckedInYesterday;

        public string Name => Hobby.Name;
        public string? Description => Hobby.Description;
        public string? ScheduleDays => Hobby.ScheduleDays;
        public string? ScheduleTime => Hobby.ScheduleTime;
        public int GoalDurationMinutes => Hobby.GoalDurationMinutes;
        public string? Category => Hobby.Category;
        public bool HasCategory     => !string.IsNullOrEmpty(Hobby.Category);
        public bool HasDescription  => !string.IsNullOrEmpty(Hobby.Description);
        public bool HasScheduleDays => !string.IsNullOrEmpty(Hobby.ScheduleDays);
        public bool HasScheduleTime => !string.IsNullOrEmpty(Hobby.ScheduleTime);

        public string CheckInIcon => IsCheckedInToday
            ? FontHelper.CHECK_IN_DONE_ICON
            : FontHelper.CHECK_IN_PENDING_ICON;

        public Color CheckInColor => IsCheckedInToday
            ? Colors.LightGreen
            : Color.FromArgb("#888");

        // ── Streak & week summary ────────────────────────────────────────────
        [ObservableProperty] private int _currentStreak;
        public string WeekSummary { get; private set; } = string.Empty;
        public string StreakDisplay => CurrentStreak == 1 ? "1-day streak" : $"{CurrentStreak}-day streak";
        public bool HasStreak => CurrentStreak > 0;
        public bool HasWeekSummary => !string.IsNullOrEmpty(WeekSummary);

        partial void OnCurrentStreakChanged(int value)
        {
            OnPropertyChanged(nameof(StreakDisplay));
            OnPropertyChanged(nameof(HasStreak));
        }

        /// <summary>Call after a new check-in to update displayed streak without full reload.</summary>
        public void IncrementStreak()
        {
            CurrentStreak += 1;
        }

        public HobbyItemViewModel(Hobby hobby, bool isCheckedInToday = false, bool isCheckedInYesterday = false, List<HobbySession>? sessions = null)
        {
            Hobby = hobby;
            _isCheckedInToday = isCheckedInToday;
            _isCheckedInYesterday = isCheckedInYesterday;
            var sessionList = sessions ?? new List<HobbySession>();
            ComputeStreak(sessionList);
            ComputeWeekSummary(sessionList);
        }

        partial void OnIsCheckedInTodayChanged(bool value)
        {
            OnPropertyChanged(nameof(CheckInIcon));
            OnPropertyChanged(nameof(CheckInColor));
        }

        // ── Private helpers ─────────────────────────────────────────────────

        private void ComputeStreak(List<HobbySession> sessions)
        {
            var dates = sessions
                .Select(s => s.Date)
                .Distinct()
                .OrderByDescending(d => d)
                .ToList();

            if (dates.Count == 0) { _currentStreak = 0; return; }

            var today     = DateTime.Now.ToString("yyyy-MM-dd");
            var yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");

            // Streak must include today or yesterday to be active
            if (dates[0] != today && dates[0] != yesterday) { _currentStreak = 0; return; }

            int streak = 1;
            for (int i = 1; i < dates.Count; i++)
            {
                var expected = DateTime.Parse(dates[i - 1]).AddDays(-1).ToString("yyyy-MM-dd");
                if (dates[i] == expected) streak++;
                else break;
            }
            _currentStreak = streak;
        }

        private void ComputeWeekSummary(List<HobbySession> sessions)
        {
            if (string.IsNullOrEmpty(Hobby.ScheduleDays)) return;

            var scheduled = Hobby.ScheduleDays.Split(',').Select(d => d.Trim()).ToHashSet();

            // Map 3-letter abbreviations to DayOfWeek
            var dayMap = new Dictionary<string, DayOfWeek>(StringComparer.OrdinalIgnoreCase)
            {
                { "Sun", DayOfWeek.Sunday }, { "Mon", DayOfWeek.Monday },
                { "Tue", DayOfWeek.Tuesday }, { "Wed", DayOfWeek.Wednesday },
                { "Thu", DayOfWeek.Thursday }, { "Fri", DayOfWeek.Friday },
                { "Sat", DayOfWeek.Saturday }
            };

            var today = DateTime.Now.Date;
            // Week starts on Monday
            int dow = (int)today.DayOfWeek;
            int daysFromMonday = dow == 0 ? 6 : dow - 1;
            var monday = today.AddDays(-daysFromMonday);

            var sessionDates = sessions.Select(s => s.Date).ToHashSet();
            int totalScheduled = 0;
            int completed = 0;

            for (var d = monday; d <= today; d = d.AddDays(1))
            {
                var abbr = d.DayOfWeek.ToString()[..3]; // "Mon", "Tue", etc.
                if (scheduled.Contains(abbr))
                {
                    totalScheduled++;
                    if (sessionDates.Contains(d.ToString("yyyy-MM-dd")))
                        completed++;
                }
            }

            WeekSummary = totalScheduled > 0 ? $"{completed}/{totalScheduled} this week" : string.Empty;
        }
    }
}
