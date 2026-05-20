using Firebase.Auth;
using Firebase.Auth.Providers;
using Firebase.Auth.Repository;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService;
using IdanMarkovApp.Service.DBService.Firebase;
using Microsoft.Extensions.Logging;
using Plugin.LocalNotification;

namespace IdanMarkovApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseLocalNotification()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
					fonts.AddFont("MaterialIcons-Regular.ttf", "MaterialIcons");
				});

            #region Dependency Injection for Views, ViewModels and Services
            builder.RegisterViews()
                   .RegisterViewModels()
                   .RegisterServices();
			#endregion

#if DEBUG
			builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        public static MauiAppBuilder RegisterViews(this MauiAppBuilder builder)
        {
            builder.Services.AddTransient<AppShell>();
            builder.Services.AddTransient<Views.LandingView>();
			builder.Services.AddTransient<Views.SignInView>();
            builder.Services.AddTransient<Views.SignUpView>();
            builder.Services.AddTransient<Views.MainPageView>();
			builder.Services.AddTransient<Views.AdminView>();
			builder.Services.AddTransient<Views.AdminPublicHobbiesView>();
			builder.Services.AddTransient<Views.UsersListView>();
            builder.Services.AddTransient<Views.AccountView>();
            builder.Services.AddTransient<Views.CreateHobbyView>();
            builder.Services.AddTransient<Views.DiscoverView>();
            builder.Services.AddTransient<Views.StatsView>();
            builder.Services.AddTransient<Views.SettingsView>();
            builder.Services.AddTransient<Views.SessionHistoryView>();
            builder.Services.AddTransient<Views.OnboardingView>();
            builder.Services.AddTransient<Views.ArchivedHobbiesView>();
			return builder;
        }

        public static MauiAppBuilder RegisterViewModels(this MauiAppBuilder builder)
        {
            builder.Services.AddTransient<ViewModels.AppShellViewModel>();
            builder.Services.AddTransient<ViewModels.LandingViewModel>();
            builder.Services.AddTransient<ViewModels.SignInViewModel>();
            builder.Services.AddTransient<ViewModels.SignUpViewModel>();
            builder.Services.AddTransient<ViewModels.MainPageViewModel>();
            builder.Services.AddTransient<ViewModels.AdminViewModel>();
            builder.Services.AddTransient<ViewModels.AdminPublicHobbiesViewModel>();
			builder.Services.AddTransient<ViewModels.UsersListViewModel>();
            builder.Services.AddTransient<ViewModels.AccountViewModel>();
            builder.Services.AddTransient<ViewModels.CreateHobbyViewModel>();
            builder.Services.AddTransient<ViewModels.DiscoverViewModel>();
            builder.Services.AddTransient<ViewModels.StatsViewModel>();
            builder.Services.AddTransient<ViewModels.SettingsViewModel>();
            builder.Services.AddTransient<ViewModels.SessionHistoryViewModel>();
            builder.Services.AddTransient<ViewModels.OnboardingViewModel>();
            builder.Services.AddTransient<ViewModels.ArchivedHobbiesViewModel>();
			return builder;
        }

        public static MauiAppBuilder RegisterServices(this MauiAppBuilder builder)
        {
            builder.Services.AddSingleton<IAppLogger, LogService>();
            builder.Services.AddSingleton<IAlertService, AlertService>();
            builder.Services.AddSingleton<IAuthService, FirebaseAuthService>();
            builder.Services.AddSingleton<Service.INotificationService, Service.NotificationService>();
            builder.Services.AddTransient<IAppUserRepository, FirebaseUsersRepository>();
            builder.Services.AddTransient<IHobbyRepository, FirebaseHobbyRepository>();
            builder.Services.AddTransient<ISessionRepository, FirebaseSessionRepository>();
            builder.Services.AddTransient<IPublicHobbyRepository, FirebasePublicHobbyRepository>();
            return builder;
        }
    }
}
