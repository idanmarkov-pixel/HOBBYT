using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace IdanMarkovApp.ViewModels
{
    public partial class OnboardingViewModel : ObservableObject
    {
        [ObservableProperty] private int _currentPage;

        public bool IsPage0 => CurrentPage == 0;
        public bool IsPage1 => CurrentPage == 1;
        public bool IsPage2 => CurrentPage == 2;

        public Color Dot0Color => CurrentPage == 0 ? Color.FromArgb("#C6426E") : Color.FromArgb("#333355");
        public Color Dot1Color => CurrentPage == 1 ? Color.FromArgb("#C6426E") : Color.FromArgb("#333355");
        public Color Dot2Color => CurrentPage == 2 ? Color.FromArgb("#C6426E") : Color.FromArgb("#333355");

        public string NextLabel => CurrentPage == 2 ? "Let's go! 🚀" : "Next";

        partial void OnCurrentPageChanged(int value)
        {
            OnPropertyChanged(nameof(IsPage0));
            OnPropertyChanged(nameof(IsPage1));
            OnPropertyChanged(nameof(IsPage2));
            OnPropertyChanged(nameof(Dot0Color));
            OnPropertyChanged(nameof(Dot1Color));
            OnPropertyChanged(nameof(Dot2Color));
            OnPropertyChanged(nameof(NextLabel));
        }

        [RelayCommand]
        private void Next()
        {
            if (CurrentPage < 2)
                CurrentPage++;
            else
                Finish();
        }

        [RelayCommand]
        private void Skip() => Finish();

        private void Finish()
        {
            var userId = (App.Current as App)?.CurrentUser?.Id;
            if (userId != null)
                Preferences.Set($"has_onboarded_{userId}", true);

            var mainPage = IPlatformApplication.Current!.Services.GetService<AppShell>();
            Application.Current!.Windows[0].Page = mainPage;
        }
    }
}
