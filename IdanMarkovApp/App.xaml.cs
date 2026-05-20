using IdanMarkovApp.Model;
using IdanMarkovApp.Views;

namespace IdanMarkovApp
{
    public partial class App : Application
    {
        public AppUser? CurrentUser { get; set; } = null;

        public App(LandingView landingView)
        {
            InitializeComponent();

            // Apply saved theme (0 = Dark, 1 = System, 2 = Light)
            var themeIndex = Preferences.Get("app_theme", 0);
            UserAppTheme = themeIndex switch
            {
                1 => AppTheme.Unspecified,
                2 => AppTheme.Light,
                _ => AppTheme.Dark
            };

            MainPage = new NavigationPage(landingView);
        }
    }
}
