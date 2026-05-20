using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Firebase.Auth;
using IdanMarkovApp.Helper;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService;
using IdanMarkovApp.Service.DBService.Firebase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IdanMarkovApp.ViewModels
{
	public partial class AccountViewModel : ObservableObject, IQueryAttributable
	{
		IAlertService _alertService;
		private readonly IAppUserRepository _dbService;
		private readonly IHobbyRepository _hobbyRepository;
		private readonly ISessionRepository _sessionRepository;

		#region Fields
		[ObservableProperty]
		private string _firstName;

		[ObservableProperty]
		private string _lastName;

		[ObservableProperty]
		private string _userEmail;

		[ObservableProperty]
		private string _userMobile;

		[ObservableProperty]
		private AppUser _recievedUser; // Used to receive user details from the UsersListPage

		[ObservableProperty]
		private bool _isDeleteButtonVisible;

		[ObservableProperty]
		private string _deleteIcon;

		[ObservableProperty]
		private bool _errorMessageIsVisible;

		[ObservableProperty]
		private string _errorMessage;

		[ObservableProperty]
		private bool _isBusy;

		[ObservableProperty]
		private string? _userImageBase64; // Base64 string for the user image

		[ObservableProperty]
		private ImageSource _userImageSource;

		// Admin stats (visible when viewing another user)
		[ObservableProperty] private int _adminHobbyCount;
		[ObservableProperty] private int _adminSessionCount;
		[ObservableProperty] private bool _hasAdminStats;
		#endregion

		//public ImageSource UserImageSource => ImageSource.FromStream(() =>
		//{
		//	byte[] bytes = Convert.FromBase64String(UserImageBase64);
		//	return new MemoryStream(bytes);
		//});


		public AccountViewModel(IAppUserRepository dbService, IAlertService alertService,
			IHobbyRepository hobbyRepository, ISessionRepository sessionRepository)
		{
			_alertService = alertService;
			_dbService = dbService;
			_hobbyRepository = hobbyRepository;
			_sessionRepository = sessionRepository;
			DeleteIcon = FontHelper.DELETE_USER_ICON;
			IsDeleteButtonVisible = false;
		}

		// Whenever the base64 string changes, auto-update the displayed image
		partial void OnUserImageBase64Changed(string? value)
		{
			if (string.IsNullOrEmpty(value))
			{
				UserImageSource = null!;
				return;
			}
			var captured = value;
			UserImageSource = ImageSource.FromStream(() =>
				new MemoryStream(Convert.FromBase64String(captured)));
		}

		[RelayCommand]
		private async Task Delete()
		{
			bool confirm = await Shell.Current.DisplayAlert(
					"Admin",
					"Are you sure you want to delete this user?",
					"Yes",
					"No"
				);

			if (confirm) //Delete User from database
			{
				try
				{
					IsBusy = true;
					await _dbService.DeleteAsync(RecievedUser);
					await Shell.Current.GoToAsync(".."); // Navigate back to the previous page
					IsBusy = false;
				}
				catch (Exception ex)
				{
					IsBusy = false;
					await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
				}
			}
		}

		[RelayCommand]
		private async Task Update()
		{
			//await Toast.Make($"Error deleting user in DB: {ex.Message}", ToastDuration.Short, 14).Show();
			ErrorMessageIsVisible = false;
			if (!Validate())
			{
				//ErrorMessageIsVisible = true;
				await _alertService.ShowAlertAsync("HOBBYT", ErrorMessage, "OK");
				return;
			}

			AppUser? user = null;

			// If RecievedUser is not null (Came from Admin), use it; otherwise, use the current user
			if (RecievedUser != null)
			{
				user = RecievedUser;
			}
			else
			{
				user = (App.Current as App)!.CurrentUser!;
			}

			IsBusy = true;
			try
			{
				user.FirstName = FirstName;
				user.LastName = LastName;
				user.UserMobile = UserMobile;

				await _dbService.UpdateAsync(user);
				IsBusy = false;

				await _alertService.ShowAlertAsync("HOBBYT", "User details updated successfully!", "OK");
			}
			catch (Exception ex)
			{
				IsBusy = false;
				await _alertService.ShowAlertAsync("HOBBYT", $"Error updating user details: {ex.Message}", "OK");
			}
		}

		[RelayCommand]
		private async Task GetUserImage()
		{
			try
			{
				var photo = await MediaPicker.Default.PickPhotoAsync(
					new MediaPickerOptions { Title = "Pick a profile photo" });
				if (photo == null) return;

				// Convert photo to base64
				string base64;
				using (var stream = await photo.OpenReadAsync())
				using (var ms = new MemoryStream())
				{
					await stream.CopyToAsync(ms);
					base64 = Convert.ToBase64String(ms.ToArray());
				}

				// Update display immediately (triggers OnUserImageBase64Changed)
				UserImageBase64 = base64;

				// Persist to Firebase
				var user = RecievedUser ?? (App.Current as App)!.CurrentUser!;
				user.ImageBase64 = base64;
				IsBusy = true;
				try
				{
					await _dbService.UpdateAsync(user);
					// Keep CurrentUser in sync when editing own profile
					if (RecievedUser == null)
						(App.Current as App)!.CurrentUser!.ImageBase64 = base64;
				}
				finally { IsBusy = false; }
			}
			catch (Exception)
			{
				await _alertService.ShowAlertAsync("HOBBYT", "Could not pick a photo.", "OK");
			}
		}

		//AccountViewModel Entry Point
		public void ApplyQueryAttributes(IDictionary<string, object> query)
		{
			RecievedUser = query.ContainsKey("selectedUser") ? (AppUser)query["selectedUser"] : null;

			if (RecievedUser != null) // Load the user from UsersListPage
			{
				LoadUserDetails(RecievedUser);
				IsDeleteButtonVisible = RecievedUser.Id != (App.Current as App)!.CurrentUser!.Id; // Show delete button if not current user
				_ = LoadAdminStatsAsync(RecievedUser.Id);
			}
			else // Load the user from CurrentUser
			{
				// If no user is received, load the current user details
				LoadUserDetails((App.Current as App)!.CurrentUser!);
			}
		}
		private async Task LoadAdminStatsAsync(string userId)
		{
			try
			{
				var hobbies  = await _hobbyRepository.GetUserHobbiesAsync(userId);
				var sessions = await _sessionRepository.GetAllUserSessionsAsync(userId);
				AdminHobbyCount  = hobbies.Count(h => h.IsActive);
				AdminSessionCount = sessions.Count;
				HasAdminStats = true;
			}
			catch { /* stats are optional */ }
		}

		private void LoadUserDetails(AppUser user)
		{
			FirstName = user.FirstName!;
			LastName = user.LastName!;
			UserEmail = user.UserEmail!;
			UserMobile = user.UserMobile!;
			UserImageBase64 = user.ImageBase64; // triggers OnUserImageBase64Changed → sets UserImageSource
		}

		#region Validation Methods
		private bool Validate()
		{
			var firstNameValid = ValidUserFirstName();
			var lastNameValid = ValidUserLastName();
			var mobileValid = ValidMobile();

			return IsEmptyValidate() && firstNameValid && lastNameValid && mobileValid;
		}
		private bool IsEmptyValidate()
		{
			// Check if any of the required fields are empty
			return !(string.IsNullOrWhiteSpace(FirstName) ||
				   string.IsNullOrWhiteSpace(LastName) ||				   
				   string.IsNullOrWhiteSpace(UserMobile));
		}
		private bool ValidUserFirstName()
		{
			if (FirstName.Length < 2)
			{
				ErrorMessage = "First name too short!";
				return false;
			}
			return true;
		}
		private bool ValidUserLastName()
		{
			if (LastName.Length < 2)
			{
				ErrorMessage = "Last name too short!";				
				return false;
			}
			return true;
		}
		private bool ValidMobile()
		{
			if (UserMobile!.Length != 10 || !UserMobile.All(char.IsDigit))
			{
				ErrorMessage = "Mobile must be exactly 10 digits!";
				return false;
			}
			return true;
		}
		#endregion

	}
}
