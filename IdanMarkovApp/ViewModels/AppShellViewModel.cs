using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Helper;
using IdanMarkovApp.Views;

namespace IdanMarkovApp.ViewModels
{
    public partial class AppShellViewModel : ObservableObject
    {
        [ObservableProperty] private bool _isAdmin = false;
        [ObservableProperty] private string _adminIcon;
        [ObservableProperty] private string _homeIcon;
        [ObservableProperty] private string _accountIcon;
        [ObservableProperty] private string _settingsIcon;

        public AppShellViewModel()
        {
            _isAdmin = (App.Current as App)!.CurrentUser!.IsAdmin;
            _adminIcon  = FontHelper.ADMIN_ICON;
            _homeIcon   = FontHelper.HOME_ICON;
            _accountIcon = FontHelper.PERSON_ICON;
            _settingsIcon = FontHelper.SETTINGS_ICON;
        }

        [RelayCommand]
        private async Task NavigateToAdminPage() =>
            await Shell.Current.GoToAsync(nameof(AdminView));

        [RelayCommand]
        private async Task NavigateToHomePage() =>
            await Shell.Current.GoToAsync("//MainPage");

        [RelayCommand]
        private async Task NavigateToAccountPage() =>
            await Shell.Current.GoToAsync(nameof(AccountView));

        [RelayCommand]
        private async Task NavigateToSettings() =>
            await Shell.Current.GoToAsync(nameof(SettingsView));
    }
}
