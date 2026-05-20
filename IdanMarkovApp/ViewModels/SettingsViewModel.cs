using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService.Firebase;
using IdanMarkovApp.Views;

namespace IdanMarkovApp.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly INotificationService _notificationService;
        private readonly IAuthService _authService;
        private readonly SignInView _signInView;

        [ObservableProperty] private bool _notificationsEnabled;
        [ObservableProperty] private string _globalLeadMinutes = "15";
        [ObservableProperty] private bool _weeklyDigestEnabled;
        [ObservableProperty] private string _appVersion = string.Empty;
        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private int _themeIndex; // 0 = Dark, 1 = System, 2 = Light

        public List<string> ThemeOptions { get; } = new() { "Dark", "System Default", "Light" };

        public SettingsViewModel(
            INotificationService notificationService,
            IAuthService authService,
            SignInView signInView)
        {
            _notificationService = notificationService;
            _authService = authService;
            _signInView = signInView;
            Load();
        }

        private void Load()
        {
            NotificationsEnabled = Preferences.Get("notifications_enabled", false);
            GlobalLeadMinutes = Preferences.Get("global_lead_minutes", 15).ToString();
            WeeklyDigestEnabled = Preferences.Get("weekly_digest_enabled", false);
            ThemeIndex = Preferences.Get("app_theme", 0);
            AppVersion = AppInfo.VersionString;
        }

        // ── property change handlers ──────────────────────────────────────────

        partial void OnNotificationsEnabledChanged(bool value)
        {
            Preferences.Set("notifications_enabled", value);
            if (value) _ = _notificationService.RequestPermissionAsync();

            // If turning off, also turn off weekly digest
            if (!value && WeeklyDigestEnabled)
                WeeklyDigestEnabled = false;
        }

        partial void OnGlobalLeadMinutesChanged(string value)
        {
            if (int.TryParse(value, out int min) && min >= 0)
                Preferences.Set("global_lead_minutes", min);
        }

        partial void OnWeeklyDigestEnabledChanged(bool value)
        {
            Preferences.Set("weekly_digest_enabled", value);
            _ = _notificationService.ScheduleWeeklyDigestAsync(value);
        }

        partial void OnThemeIndexChanged(int value)
        {
            Preferences.Set("app_theme", value);
            Application.Current!.UserAppTheme = value switch
            {
                1 => AppTheme.Unspecified,
                2 => AppTheme.Light,
                _ => AppTheme.Dark
            };
        }

        // ── commands ──────────────────────────────────────────────────────────

        [RelayCommand]
        private async Task NavigateToArchivedHobbies() =>
            await Shell.Current.GoToAsync(nameof(Views.ArchivedHobbiesView));

        [RelayCommand]
        private void SignOut()
        {
            // Clear any saved "remember me" credentials
            SecureStorage.Remove("remembered_email");
            SecureStorage.Remove("remembered_pwd");

            (App.Current as App)!.CurrentUser = null;
            Application.Current!.Windows[0].Page = new NavigationPage(_signInView);
        }
    }
}
