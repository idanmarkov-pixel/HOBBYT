using IdanMarkovApp.ViewModels;
using IdanMarkovApp.Views;

namespace IdanMarkovApp
{
    public partial class AppShell : Shell
    {
        public AppShell(AppShellViewModel vm)
        {
            InitializeComponent();
			BindingContext = vm;
			Routing.RegisterRoute(nameof(MainPageView), typeof(MainPageView));
			Routing.RegisterRoute(nameof(AdminView), typeof(AdminView));
			Routing.RegisterRoute(nameof(AdminPublicHobbiesView), typeof(AdminPublicHobbiesView));
			Routing.RegisterRoute(nameof(AccountView), typeof(AccountView));
			Routing.RegisterRoute(nameof(UsersListView), typeof(UsersListView));
			Routing.RegisterRoute(nameof(CreateHobbyView), typeof(CreateHobbyView));
			Routing.RegisterRoute(nameof(DiscoverView), typeof(DiscoverView));
			Routing.RegisterRoute(nameof(StatsView), typeof(StatsView));
			Routing.RegisterRoute(nameof(SettingsView), typeof(SettingsView));
			Routing.RegisterRoute(nameof(SessionHistoryView), typeof(SessionHistoryView));
			Routing.RegisterRoute(nameof(ArchivedHobbiesView), typeof(ArchivedHobbiesView));

		}
	}
}
