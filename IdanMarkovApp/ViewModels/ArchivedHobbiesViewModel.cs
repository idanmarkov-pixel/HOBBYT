using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService;
using System.Collections.ObjectModel;

namespace IdanMarkovApp.ViewModels
{
    public partial class ArchivedHobbiesViewModel : ObservableObject
    {
        private readonly IHobbyRepository _hobbyRepository;
        private readonly IPublicHobbyRepository _publicHobbyRepository;
        private readonly IAlertService _alertService;

        [ObservableProperty] private ObservableCollection<Hobby> _archivedHobbies = new();
        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private bool _hasNoHobbies;

        public ArchivedHobbiesViewModel(IHobbyRepository hobbyRepository,
            IPublicHobbyRepository publicHobbyRepository, IAlertService alertService)
        {
            _hobbyRepository = hobbyRepository;
            _publicHobbyRepository = publicHobbyRepository;
            _alertService = alertService;
        }

        public async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var userId = (App.Current as App)!.CurrentUser!.Id;
                var all = await _hobbyRepository.GetUserHobbiesAsync(userId);
                var archived = all.Where(h => !h.IsActive).ToList();
                ArchivedHobbies = new ObservableCollection<Hobby>(archived);
                HasNoHobbies = ArchivedHobbies.Count == 0;
            }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task Restore(Hobby hobby)
        {
            IsBusy = true;
            try
            {
                hobby.IsActive = true;
                await _hobbyRepository.UpdateAsync(hobby);
                ArchivedHobbies.Remove(hobby);
                HasNoHobbies = ArchivedHobbies.Count == 0;
                IsBusy = false;
                await _alertService.ShowAlertAsync("HOBBYT", $"\"{hobby.Name}\" has been restored!", "OK");
                await Shell.Current.GoToAsync("//MainPage");
            }
            catch (Exception ex)
            {
                await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
            }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task DeletePermanently(Hobby hobby)
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Delete Permanently",
                $"Permanently delete \"{hobby.Name}\"? This cannot be undone and all session history will be lost.",
                "Delete", "Cancel");
            if (!confirm) return;

            IsBusy = true;
            try
            {
                await _hobbyRepository.DeleteAsync(hobby.UserId, hobby.Id);
                if (hobby.IsPublic)
                    await _publicHobbyRepository.DeleteAsync(hobby.Id);
                ArchivedHobbies.Remove(hobby);
                HasNoHobbies = ArchivedHobbies.Count == 0;
                IsBusy = false;
                await _alertService.ShowAlertAsync("HOBBYT", $"\"{hobby.Name}\" has been permanently deleted.", "OK");
            }
            catch (Exception ex)
            {
                await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
            }
            finally { IsBusy = false; }
        }
    }
}
