using CommunityToolkit.Mvvm.ComponentModel;
using IdanMarkovApp.Service.DBService;
using System.Collections.ObjectModel;

namespace IdanMarkovApp.ViewModels
{
    public partial class StatsViewModel : ObservableObject
    {
        private readonly IHobbyRepository _hobbyRepository;
        private readonly ISessionRepository _sessionRepository;

        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private ObservableCollection<HobbyStatsItemViewModel> _hobbyStats = new();
        [ObservableProperty] private int _monthSessions;
        [ObservableProperty] private string _monthTimeDisplay = "0 min";
        [ObservableProperty] private string _monthLabel = string.Empty;
        [ObservableProperty] private bool _hasData;
        public bool HasNoData => !HasData;

        public StatsViewModel(IHobbyRepository hobbyRepository, ISessionRepository sessionRepository)
        {
            _hobbyRepository = hobbyRepository;
            _sessionRepository = sessionRepository;
        }

        public async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var user = (App.Current as App)!.CurrentUser!;
                var hobbies = await _hobbyRepository.GetUserHobbiesAsync(user.Id);
                var allSessions = await _sessionRepository.GetAllUserSessionsAsync(user.Id);

                MonthLabel = DateTime.Today.ToString("MMMM yyyy");
                var thisMonth = DateTime.Today.ToString("yyyy-MM");
                var monthSessions = allSessions.Where(s => s.Date.StartsWith(thisMonth)).ToList();
                MonthSessions = monthSessions.Count;
                int monthMin = monthSessions.Sum(s => s.DurationMinutes);
                MonthTimeDisplay = monthMin >= 60 ? $"{monthMin / 60}h {monthMin % 60}m" : $"{monthMin} min";

                HobbyStats.Clear();
                foreach (var hobby in hobbies.Where(h => h.IsActive))
                {
                    var sessions = allSessions.Where(s => s.HobbyId == hobby.Id).ToList();
                    HobbyStats.Add(new HobbyStatsItemViewModel(hobby, sessions));
                }

                HasData = HobbyStats.Count > 0;
                OnPropertyChanged(nameof(HasNoData));
            }
            finally { IsBusy = false; }
        }
    }
}
