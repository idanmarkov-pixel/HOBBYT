using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service.DBService;
using IdanMarkovApp.Views;
using System.Collections.ObjectModel;

namespace IdanMarkovApp.ViewModels
{
    public partial class DiscoverViewModel : ObservableObject
    {
        private readonly IPublicHobbyRepository _publicHobbyRepository;
        private readonly IHobbyRepository _hobbyRepository;
        private List<Hobby> _allPublicHobbies = new();
        private HashSet<string> _userHobbyNames = new(StringComparer.OrdinalIgnoreCase);

        [ObservableProperty] private ObservableCollection<PublicHobbyItemViewModel> _publicHobbies = new();
        [ObservableProperty] private string _searchText = string.Empty;
        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private bool _hasNoHobbies;
        [ObservableProperty] private string _selectedCategory = "All";
        [ObservableProperty] private bool _isTrending;   // false = Latest, true = Trending

        public string SortLabel => IsTrending ? "🔥 Trending" : "🕐 Latest";

        public List<string> FilterCategories { get; } = new()
        {
            "All", "Sports", "Music", "Art", "Technology", "Learning", "Wellness", "Social", "Other"
        };

        public DiscoverViewModel(IPublicHobbyRepository publicHobbyRepository, IHobbyRepository hobbyRepository)
        {
            _publicHobbyRepository = publicHobbyRepository;
            _hobbyRepository = hobbyRepository;
        }

        partial void OnSearchTextChanged(string value)        => ApplyFilter();
        partial void OnSelectedCategoryChanged(string value)  => ApplyFilter();
        partial void OnIsTrendingChanged(bool value)
        {
            OnPropertyChanged(nameof(SortLabel));
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            IEnumerable<Hobby> filtered = _allPublicHobbies;

            // Category filter
            if (SelectedCategory != "All")
                filtered = filtered.Where(h => h.Category == SelectedCategory);

            // Text search
            if (!string.IsNullOrWhiteSpace(SearchText))
                filtered = filtered.Where(h =>
                    h.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    (h.Description?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (h.CreatorName?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false));

            // Sort
            filtered = IsTrending
                ? filtered.OrderByDescending(h => h.AddCount)
                : filtered.OrderByDescending(h => h.CreatedDate ?? string.Empty);

            // Wrap each hobby with the "already added" flag
            PublicHobbies = new ObservableCollection<PublicHobbyItemViewModel>(
                filtered.Select(h => new PublicHobbyItemViewModel(h, _userHobbyNames.Contains(h.Name))));

            HasNoHobbies = PublicHobbies.Count == 0;
        }

        public async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var userId = (App.Current as App)!.CurrentUser!.Id;

                // Load public hobbies and current user's own hobbies in parallel
                var publicTask = _publicHobbyRepository.GetAllAsync();
                var userTask   = _hobbyRepository.GetUserHobbiesAsync(userId);

                await Task.WhenAll(publicTask, userTask);

                _allPublicHobbies  = publicTask.Result;
                _userHobbyNames    = new HashSet<string>(
                    userTask.Result.Select(h => h.Name),
                    StringComparer.OrdinalIgnoreCase);

                ApplyFilter();
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void SelectCategory(string category)
        {
            SelectedCategory = category;
        }

        [RelayCommand]
        private void ToggleSort()
        {
            IsTrending = !IsTrending;
        }

        [RelayCommand]
        private async Task AddToMyHobbies(PublicHobbyItemViewModel item)
        {
            var hobby = item.Hobby;

            // Increment popularity counter on the public hobby
            hobby.AddCount++;
            _ = _publicHobbyRepository.UpdateAsync(hobby); // fire-and-forget

            await Shell.Current.GoToAsync(nameof(CreateHobbyView),
                new Dictionary<string, object> { { "templateHobby", hobby } });
        }
    }
}
