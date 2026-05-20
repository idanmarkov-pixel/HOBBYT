using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService;
using System.Collections.ObjectModel;

namespace IdanMarkovApp.ViewModels
{
    public partial class SessionHistoryViewModel : ObservableObject, IQueryAttributable
    {
        private readonly ISessionRepository _sessionRepository;
        private readonly IAlertService _alertService;

        [ObservableProperty] private string _hobbyName = string.Empty;
        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private ObservableCollection<HobbySession> _sessions = new();
        [ObservableProperty] private bool _hasNoSessions;

        private string _hobbyId = string.Empty;
        private string _userId = string.Empty;

        public SessionHistoryViewModel(ISessionRepository sessionRepository, IAlertService alertService)
        {
            _sessionRepository = sessionRepository;
            _alertService = alertService;
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("hobbyId", out var id))
                _hobbyId = id.ToString()!;
            if (query.TryGetValue("hobbyName", out var name))
                HobbyName = name.ToString()!;
            _userId = (App.Current as App)!.CurrentUser!.Id;
        }

        public async Task LoadAsync()
        {
            if (string.IsNullOrEmpty(_hobbyId)) return;

            IsBusy = true;
            try
            {
                var list = await _sessionRepository.GetSessionsForHobbyAsync(_userId, _hobbyId);
                var sorted = list.OrderByDescending(s => s.Date).ToList();
                Sessions = new ObservableCollection<HobbySession>(sorted);
                HasNoSessions = Sessions.Count == 0;
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private async Task EditSession(HobbySession session)
        {
            string? durationStr = await Shell.Current.DisplayPromptAsync(
                "Edit Session",
                "Update duration (minutes):",
                accept: "Save",
                cancel: "Cancel",
                placeholder: session.DurationMinutes.ToString(),
                initialValue: session.DurationMinutes.ToString(),
                keyboard: Keyboard.Numeric);

            if (durationStr == null) return;

            if (!int.TryParse(durationStr, out int newMinutes) || newMinutes <= 0)
            {
                await _alertService.ShowAlertAsync("HOBBYT", "Please enter a valid number of minutes.", "OK");
                return;
            }

            string? newNotes = await Shell.Current.DisplayPromptAsync(
                "Session Notes",
                "Update notes (optional):",
                accept: "Save",
                cancel: "Skip",
                placeholder: "Add notes...",
                initialValue: session.Notes ?? string.Empty);

            IsBusy = true;
            try
            {
                session.DurationMinutes = newMinutes;
                if (newNotes != null) session.Notes = newNotes.Trim();
                await _sessionRepository.UpdateSessionAsync(session);

                // Refresh the item in the list so UI updates
                var idx = Sessions.IndexOf(session);
                if (idx >= 0) { Sessions.RemoveAt(idx); Sessions.Insert(idx, session); }
            }
            catch (Exception ex)
            {
                await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
            }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task DeleteSession(HobbySession session)
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Delete Session",
                $"Remove the {session.DurationMinutes}-min session from {session.Date}?",
                "Delete", "Cancel");

            if (!confirm) return;

            IsBusy = true;
            try
            {
                await _sessionRepository.DeleteSessionAsync(_userId, _hobbyId, session.Id);
                Sessions.Remove(session);
                HasNoSessions = Sessions.Count == 0;
            }
            catch (Exception ex)
            {
                await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
            }
            finally { IsBusy = false; }
        }
    }
}
