using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Firebase.Auth;
using IdanMarkovApp.Helper;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service.DBService;
using IdanMarkovApp.Service.DBService.Firebase;
using IdanMarkovApp.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace IdanMarkovApp.ViewModels
{
	public partial class SignUpViewModel : ObservableObject
	{
		private AppUser? newUser;		
		private readonly IAppUserRepository _dbService;

		private string _fName;
		private string _lName;
		private string _uEmail;
		private string _uPassword;
		private string _uMobile;

		#region Properties
		public INavigation Navigation { get; set; }
		public string FName
		{
			get => _fName;
			set
			{
				if (_fName != value)
				{
					_fName = value;
					OnPropertyChanged();
					(SignUpCommand as Command).ChangeCanExecute();
				}
			}
		}
		public string LName
		{
			get => _lName;
			set
			{
				if (_lName != value)
				{
					_lName = value; 
					OnPropertyChanged();
					(SignUpCommand as Command).ChangeCanExecute();
				}
			}
		}
		public string UEmail
		{
			get => _uEmail;
			set
			{
				if (_uEmail != value)
				{
					_uEmail = value; 
					OnPropertyChanged();
					(SignUpCommand as Command).ChangeCanExecute();
				}
			}
		}
		public string UPassword
		{
			get => _uPassword;
			set
			{
				if (_uPassword != value)
				{
					_uPassword = value; 
					OnPropertyChanged();
					(SignUpCommand as Command).ChangeCanExecute();
				}
			}
		}
		public string UMobile
		{
			get => _uMobile;
			set
			{
				if (_uMobile != value)
				{
					_uMobile = value; 
					OnPropertyChanged();
					(SignUpCommand as Command).ChangeCanExecute();
				}
			}
		}

		[ObservableProperty]
		private bool _isBusy;

		[ObservableProperty]
		private string _passwordIconCode;

		[ObservableProperty]
		private bool _entryAsPassword;

		[ObservableProperty]
		private bool _signUpMessageVisible;

		[ObservableProperty]
		private string _errorMessage;

		public ICommand SignUpCommand { get; }

		#endregion

		public SignUpViewModel(IAppUserRepository dbService)
		{
			_fName = string.Empty;
			_lName = string.Empty;
			_uEmail = string.Empty;
			_uPassword = string.Empty;
			_uMobile = string.Empty;
			_isBusy = false;
			_dbService = dbService;
			_entryAsPassword = true;
			_passwordIconCode = FontHelper.OPEN_EYE_ICON;
			SignUpCommand = new Command(SignUp, Validate);
		}

		private async void SignUp()
		{
			//Show Progress Bar
			IsBusy = true;

			newUser = new AppUser()
			{				
				FirstName = FName,
				LastName = LName,
				UserEmail = UEmail,
				UserPassword = UPassword,
				UserMobile = UMobile,
				RegDate = DateTime.Now.ToShortDateString(),
				UBDate = DateTime.Now.ToShortDateString()
			};

			try
			{
				newUser.Id = await _dbService!.CreateAsync(newUser);

				IsBusy = false;

				// Don't auto-login -- user must verify email first
				await Application.Current!.Windows[0].Page!.DisplayAlert(
					"Almost there!",
					"We sent a verification link to " + newUser.UserEmail + ". Please verify before signing in.",
					"OK");

				await Navigation!.PopAsync();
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
		private async Task NavigateToSignIn()
		{
			await Navigation!.PopAsync();
		}
		private bool Validate()
		{
			var fnameOK  = FName?.Trim().Length >= 2;
			var lnameOK  = LName?.Trim().Length >= 2;
			var emailOK  = IsValidEmail(UEmail);
			var passOK   = UPassword?.Length >= 6;
			var mobileOK = UMobile?.Length == 10 && UMobile.All(char.IsDigit);

			return fnameOK && lnameOK && emailOK && passOK && mobileOK;
		}

		private static bool IsValidEmail(string? email)
		{
			if (string.IsNullOrWhiteSpace(email)) return false;
			var at = email.IndexOf('@');
			if (at <= 0) return false;
			var dot = email.LastIndexOf('.');
			return dot > at + 1 && dot < email.Length - 1;
		}
		private void ShowErrorMessage(string message)
		{
			SignUpMessageVisible = true;
			ErrorMessage = message;
		}
	}
}
