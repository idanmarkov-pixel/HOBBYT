using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService;
using IdanMarkovApp.Views;
using System.Collections.ObjectModel;

namespace IdanMarkovApp.ViewModels
{
    public partial class MainPageViewModel : ObservableObject
    {
        private readonly IHobbyRepository _hobbyRepository;
        private readonly ISessionRepository _sessionRepository;
        private readonly IAlertService _alertService;

        [ObservableProperty] private string _greeting = string.Empty;
        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private bool _isRefreshing;
        [ObservableProperty] private ObservableCollection<HobbyItemViewModel> _hobbyItems = new();
        [ObservableProperty] private HobbyItemViewModel? _selectedHobby;
        [ObservableProperty] private bool _showWelcomeBanner;

        public bool HasHobbies => HobbyItems.Count > 0;
        public bool HasNoHobbies => HobbyItems.Count == 0;

        public MainPageViewModel(IHobbyRepository hobbyRepository, ISessionRepository sessionRepository, IAlertService alertService)
        {
            _hobbyRepository = hobbyRepository;
            _sessionRepository = sessionRepository;
            _alertService = alertService;
            var userId = (App.Current as App)!.CurrentUser!.Id;
            Greeting = "Hello, " + (App.Current as App)!.CurrentUser!.FirstName + "!";
            ShowWelcomeBanner = !Preferences.Get($"has_welcomed_{userId}", false);
        }

        partial void OnHobbyItemsChanged(ObservableCollection<HobbyItemViewModel> value)
        {
            OnPropertyChanged(nameof(HasHobbies));
            OnPropertyChanged(nameof(HasNoHobbies));
        }

        partial void OnSelectedHobbyChanged(HobbyItemViewModel? value)
        {
            if (value == null) return;
            EditHobbyCommand.Execute(value);
            SelectedHobby = null;
        }

        public async Task LoadHobbiesAsync()
        {
            var userId = (App.Current as App)!.CurrentUser!.Id;
            string today = DateTime.Now.ToString("yyyy-MM-dd");

            IsBusy = true;
            try
            {
                var hobbies = (await _hobbyRepository.GetUserHobbiesAsync(userId))
                    .Where(h => h.IsActive)
                    .ToList();
                var sessions = await _sessionRepository.GetAllUserSessionsAsync(userId);
                var yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");

                var checkedInToday = sessions
                    .Where(s => s.Date == today)
                    .Select(s => s.HobbyId)
                    .ToHashSet();
                var checkedInYesterday = sessions
                    .Where(s => s.Date == yesterday)
                    .Select(s => s.HobbyId)
                    .ToHashSet();

                var sessionsByHobby = sessions
                    .GroupBy(s => s.HobbyId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                HobbyItems = new ObservableCollection<HobbyItemViewModel>(
                    hobbies.Select(h => new HobbyItemViewModel(
                        h,
                        checkedInToday.Contains(h.Id),
                        checkedInYesterday.Contains(h.Id),
                        sessionsByHobby.GetValueOrDefault(h.Id, new List<HobbySession>())))
                );

                OnPropertyChanged(nameof(HasHobbies));
                OnPropertyChanged(nameof(HasNoHobbies));
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private async Task CheckIn(HobbyItemViewModel item)
        {
            var todayStr    = DateTime.Now.ToString("yyyy-MM-dd");
            var yesterdayStr = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            string logDate  = todayStr;

            // ── Decide which date to log for ────────────────────────────────
            if (item.IsCheckedInToday && item.IsCheckedInYesterday)
            {
                await _alertService.ShowAlertAsync("HOBBYT",
                    $"You've already logged \"{item.Name}\" for both today and yesterday!", "OK");
                return;
            }
            else if (item.IsCheckedInToday)
            {
                bool goYesterday = await Shell.Current.DisplayAlert(
                    "Already logged today",
                    $"Did you forget to log yesterday's session for \"{item.Name}\"?",
                    "Log Yesterday", "Cancel");
                if (!goYesterday) return;
                logDate = yesterdayStr;
            }
            else if (!item.IsCheckedInYesterday)
            {
                // Haven't logged either day — offer a choice
                string? when = await Shell.Current.DisplayActionSheet(
                    "When are you logging?", "Cancel", null,
                    "Today", "Yesterday (forgot to log)");
                if (when == null || when == "Cancel") return;
                if (when.StartsWith("Yesterday")) logDate = yesterdayStr;
            }
            // else: already logged yesterday but not today → logDate stays today

            // ── Duration prompt ─────────────────────────────────────────────
            string? input = await Shell.Current.DisplayPromptAsync(
                "Check In",
                $"How many minutes did you practice \"{item.Name}\"?",
                accept: "Save",
                cancel: "Cancel",
                placeholder: item.GoalDurationMinutes.ToString(),
                initialValue: item.GoalDurationMinutes.ToString(),
                keyboard: Keyboard.Numeric);

            if (input == null) return;

            if (!int.TryParse(input, out int minutes) || minutes <= 0)
            {
                await _alertService.ShowAlertAsync("HOBBYT", "Please enter a valid number of minutes.", "OK");
                return;
            }

            // ── Optional notes ───────────────────────────────────────────────
            string? notes = await Shell.Current.DisplayPromptAsync(
                "Session Notes",
                "Anything to note about this session? (optional)",
                accept: "Save",
                cancel: "Skip",
                placeholder: "e.g. Felt great, tried something new...",
                maxLength: 200,
                keyboard: Keyboard.Default);

            var userId = (App.Current as App)!.CurrentUser!.Id;
            var session = new HobbySession
            {
                UserId = userId,
                HobbyId = item.Hobby.Id,
                Date = logDate,
                DurationMinutes = minutes,
                Notes = notes?.Trim()
            };

            IsBusy = true;
            try
            {
                await _sessionRepository.LogSessionAsync(session);

                if (logDate == todayStr)
                {
                    item.IsCheckedInToday = true;
                    int newStreak = item.CurrentStreak + 1;
                    item.IncrementStreak();
                    IsBusy = false;

                    // Milestone toasts only for today's check-in
                    (string title, string msg)? milestone = newStreak switch
                    {
                        3   => ("3-Day Streak! 🔥",  "You practiced 3 days in a row — you're building a real habit!"),
                        7   => ("1 Week Streak! 🏆",  "7 consecutive days! One full week of progress."),
                        14  => ("2 Week Streak! 💪",  "Two weeks straight! You're unstoppable."),
                        30  => ("30-Day Streak! 🚀",  "An entire month of consistency. Incredible!"),
                        100 => ("100-Day Streak! 🌟", "100 days! You've reached legendary status."),
                        _   => null
                    };
                    if (milestone.HasValue)
                        await _alertService.ShowAlertAsync(milestone.Value.title, milestone.Value.msg, "Let's go! 🎉");
                }
                else
                {
                    item.IsCheckedInYesterday = true;
                    IsBusy = false;
                }
            }
            catch (Exception ex)
            {
                IsBusy = false;
                await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
            }
        }

        [RelayCommand]
        private async Task Refresh()
        {
            IsRefreshing = true;
            await LoadHobbiesAsync();
            IsRefreshing = false;
        }

        [RelayCommand]
        private async Task AddHobby()
        {
            await Shell.Current.GoToAsync(nameof(CreateHobbyView));
        }

        [RelayCommand]
        private async Task Discover()
        {
            await Shell.Current.GoToAsync(nameof(DiscoverView));
        }

        [RelayCommand]
        private async Task ViewStats()
        {
            await Shell.Current.GoToAsync(nameof(StatsView));
        }

        [RelayCommand]
        private void DismissWelcome()
        {
            var userId = (App.Current as App)!.CurrentUser!.Id;
            Preferences.Set($"has_welcomed_{userId}", true);
            ShowWelcomeBanner = false;
        }

        [RelayCommand]
        private async Task EditHobby(HobbyItemViewModel item)
        {
            await Shell.Current.GoToAsync(nameof(CreateHobbyView),
                new Dictionary<string, object> { { "editHobby", item.Hobby } });
        }

        [RelayCommand]
        private async Task ViewHistory(HobbyItemViewModel item)
        {
            await Shell.Current.GoToAsync(nameof(SessionHistoryView),
                new Dictionary<string, object>
                {
                    { "hobbyId",   item.Hobby.Id },
                    { "hobbyName", item.Hobby.Name ?? "Sessions" }
                });
        }
    }
}
