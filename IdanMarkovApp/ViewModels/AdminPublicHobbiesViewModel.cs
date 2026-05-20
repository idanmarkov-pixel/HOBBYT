using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService;
using System.Collections.ObjectModel;

namespace IdanMarkovApp.ViewModels
{
    public partial class AdminPublicHobbiesViewModel : ObservableObject
    {
        private readonly IPublicHobbyRepository _publicHobbyRepository;
        private readonly IAlertService _alertService;

        [ObservableProperty] private ObservableCollection<Hobby> _hobbies = new();
        [ObservableProperty] private bool _isBusy;

        public AdminPublicHobbiesViewModel(IPublicHobbyRepository publicHobbyRepository, IAlertService alertService)
        {
            _publicHobbyRepository = publicHobbyRepository;
            _alertService = alertService;
        }

        internal async void OnAppearing() => await LoadAsync();

        private async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var all = await _publicHobbyRepository.GetAllAsync();
                Hobbies.Clear();
                foreach (var h in all.OrderByDescending(h => h.AddCount).ThenBy(h => h.Name))
                    Hobbies.Add(h);
            }
            catch (Exception ex)
            {
                await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
            }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task Delete(Hobby hobby)
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Remove Hobby",
                $"Remove \"{hobby.Name}\" from the community list?\nThis cannot be undone.",
                "Remove", "Cancel");

            if (!confirm) return;

            IsBusy = true;
            try
            {
                await _publicHobbyRepository.DeleteAsync(hobby.Id);
                Hobbies.Remove(hobby);
            }
            catch (Exception ex)
            {
                await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
            }
            finally { IsBusy = false; }
        }
    }
}
