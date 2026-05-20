using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Service.DBService;

namespace IdanMarkovApp.ViewModels
{
    public partial class AdminViewModel : ObservableObject
    {
        private readonly IPublicHobbyRepository _publicHobbyRepository;
        private readonly IAppUserRepository _userRepository;

        [ObservableProperty] private string _adminName = string.Empty;
        [ObservableProperty] private int _totalUsers;
        [ObservableProperty] private int _totalPublicHobbies;
        [ObservableProperty] private bool _isBusy;

        public AdminViewModel(IPublicHobbyRepository publicHobbyRepository, IAppUserRepository userRepository)
        {
            _publicHobbyRepository = publicHobbyRepository;
            _userRepository = userRepository;

            var user = (App.Current as App)?.CurrentUser;
            AdminName = user != null ? $"{user.FirstName} {user.LastName}" : "Admin";
        }

        internal async void OnAppearing() => await LoadStatsAsync();

        private async Task LoadStatsAsync()
        {
            IsBusy = true;
            try
            {
                var usersTask   = _userRepository.GetAllUserAsync();
                var hobbiesTask = _publicHobbyRepository.GetAllAsync();
                await Task.WhenAll(usersTask, hobbiesTask);
                TotalUsers         = usersTask.Result.Count;
                TotalPublicHobbies = hobbiesTask.Result.Count;
            }
            catch { /* stats are optional — silently ignore */ }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task NavigateToUsersListView() =>
            await Shell.Current.GoToAsync("UsersListView");

        [RelayCommand]
        private async Task NavigateToPublicHobbiesView() =>
            await Shell.Current.GoToAsync("AdminPublicHobbiesView");
    }
}
