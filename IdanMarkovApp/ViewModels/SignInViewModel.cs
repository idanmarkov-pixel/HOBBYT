using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Firebase.Auth;
using Firebase.Auth.Repository;
using IdanMarkovApp.Helper;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService;
using IdanMarkovApp.Service.DBService.Firebase;
using IdanMarkovApp.Views;
using Microsoft.Maui.Controls;
using System.Windows.Input;

namespace IdanMarkovApp.ViewModels
{
	public partial class SignInViewModel : ObservableObject
	{
		private readonly Page _page;
		private readonly IAppUserRepository _dbService;
		private readonly IAuthService _authService;

		private string _userEmail;
		private string _userPassword;

		#region Properties
		public string UserEmail
		{
			get => _userEmail;
			set
			{
				if (_userEmail != value)
				{
					_userEmail = value;
					OnPropertyChanged();
					(SignInCommand as Command).ChangeCanExecute();

				}
			}
		}
		public string UserPassword
		{
			get => _userPassword;
			set
			{
				if (_userPassword != value)
				{
					_userPassword = value;
					OnPropertyChanged();
					(SignInCommand as Command).ChangeCanExecute();
				}
			}
		}	

		[ObservableProperty]
		private string _passwordIconCode;

		[ObservableProperty]
		private bool _entryAsPassword;

		[ObservableProperty]
		private bool _signInMessageVisible;

		[ObservableProperty]
		private bool _isRememberMeChecked;

		[ObservableProperty]
		private bool _isDebugMode;

		[ObservableProperty]
		private string _errorMessage;

		[ObservableProperty]
		private bool _isBusy;
		public bool IsNotBusy => !IsBusy;
		partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(IsNotBusy));

		public INavigation Navigation { get; set; }

		//public string Name => "Wellcome " + _authClient.User?.Info?.DisplayName!;		
		#endregion

		public ICommand SignInCommand { get; }

		public SignInViewModel(SignUpView view, IAppUserRepository dbService, IAuthService authService)
		{
			_userEmail = string.Empty;
			_userPassword = string.Empty;
			_page = view;
			_isBusy = false;
			_dbService = dbService;
			_authService = authService;
			_isDebugMode = false;
			_entryAsPassword = true;
			_passwordIconCode = FontHelper.OPEN_EYE_ICON;
			SignInCommand = new Command(SignIn, () =>
				!(string.IsNullOrEmpty(UserEmail) || string.IsNullOrEmpty(UserPassword)));
			_ = TryLoadRememberedAsync();
		}

		private async Task TryLoadRememberedAsync()
		{
			try
			{
				var email = await SecureStorage.GetAsync("remembered_email");
				var pwd   = await SecureStorage.GetAsync("remembered_pwd");
				if (!string.IsNullOrEmpty(email))
				{
					UserEmail = email;
					UserPassword = pwd ?? string.Empty;
					IsRememberMeChecked = true;
				}
			}
			catch { /* SecureStorage unavailable on this platform/simulator */ }
		}

		private async void SignIn()
		{
			// Client-side validation
			if (!IsValidEmail(UserEmail))
			{
				ShowErrorMessage("Please enter a valid email address.");
				return;
			}
			if (UserPassword.Length < 6)
			{
				ShowErrorMessage("Password must be at least 6 characters.");
				return;
			}

			//Show Progress Bar
			IsBusy = true;
			try
			{
				var user = await _dbService.SignInAsync(UserEmail!, UserPassword!);

				// Persist or clear remember-me credentials
				if (IsRememberMeChecked)
				{
					await SecureStorage.SetAsync("remembered_email", UserEmail);
					await SecureStorage.SetAsync("remembered_pwd",   UserPassword);
				}
				else
				{
					SecureStorage.Remove("remembered_email");
					SecureStorage.Remove("remembered_pwd");
				}

				IsBusy = false;

				//Set CurrentUser
				(App.Current as App)!.CurrentUser = user;

				// Show onboarding on first login, otherwise go straight to the shell
				bool hasOnboarded = Preferences.Get($"has_onboarded_{user.Id}", false);
				if (!hasOnboarded)
				{
					var onboarding = IPlatformApplication.Current!.Services.GetService<Views.OnboardingView>();
					Application.Current!.Windows[0].Page = new NavigationPage(onboarding);
				}
				else
				{
					var mainPage = IPlatformApplication.Current!.Services.GetService<AppShell>();
					Application.Current!.Windows[0].Page = mainPage;
				}
			}
			catch (Exception ex) when (ex.Message == "EMAIL_NOT_VERIFIED")
			{
				IsBusy = false;
				ShowErrorMessage("Email not verified. We've sent a new link — check your inbox.");
			}
			catch (Exception ex)
			{
				IsBusy = false;
				ShowErrorMessage(ex.Message);
			}
		}

		[RelayCommand]
		private void TogglePassword()
		{
			EntryAsPassword = !EntryAsPassword;
			if (EntryAsPassword)
				PasswordIconCode = FontHelper.OPEN_EYE_ICON;
			else
				PasswordIconCode = FontHelper.CLOSED_EYE_ICON;
		}

		[RelayCommand]
		private async Task ForgotPassword()
		{
			var email = await Application.Current!.Windows[0].Page!.DisplayPromptAsync(
				"Forgot Password",
				"Enter your email and we'll send you a reset link.",
				accept: "Send",
				cancel: "Cancel",
				placeholder: "your@email.com",
				keyboard: Microsoft.Maui.Keyboard.Email,
				initialValue: UserEmail);

			if (string.IsNullOrWhiteSpace(email)) return;

			IsBusy = true;
			try
			{
				await _authService.ResetPasswordAsync(email.Trim());
				IsBusy = false;
				await Application.Current!.Windows[0].Page!.DisplayAlert(
					"HOBBYT", "Reset link sent! Check your inbox.", "OK");
			}
			catch (Exception ex)
			{
				IsBusy = false;
				ShowErrorMessage(ex.Message);
			}
		}

		[RelayCommand]
		private async Task NavigateToSignUp()
		{
			await Navigation!.PushAsync(_page);
		}	
		private static bool IsValidEmail(string email)
		{
			if (string.IsNullOrWhiteSpace(email)) return false;
			var at = email.IndexOf('@');
			if (at <= 0) return false;
			var dot = email.LastIndexOf('.');
			return dot > at + 1 && dot < email.Length - 1;
		}

		private void ShowErrorMessage(string message)
		{
			SignInMessageVisible = true;
			ErrorMessage = message;
		}
	}
}
