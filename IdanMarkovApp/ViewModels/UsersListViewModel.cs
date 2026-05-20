using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Firebase.Auth;
using Firebase.Database.Streaming;
using IdanMarkovApp.Helper;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService;
using IdanMarkovApp.Service.DBService.Firebase;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace IdanMarkovApp.ViewModels
{
	public partial class UsersListViewModel : ObservableObject
	{
		private readonly IAppLogger _appLogger;
		private readonly IAlertService _alertService;
		private readonly IAppUserRepository _dbService;

		IDisposable? _dbSubscription; // Cancel subscription to db updates when not needed
		private List<AppUser> _allUsers = new(); //List of users to be displayed
		public ObservableCollection<AppUser> AllUsers { get; set; }

		[ObservableProperty]
		private AppUser? _selectedUser;

		[ObservableProperty]
		private bool _isBusy;

		[ObservableProperty]
		private string _filterIcon;

		[ObservableProperty]
		private string _searchText;

		//public Command? GetAllUsersCommand { get { return new Command(GetUsersListFromDB); } }

		public UsersListViewModel(IAlertService alertService, IAppUserRepository dbService, IAppLogger appLogger)
		{
			_appLogger = appLogger;
			_alertService = alertService;
			_dbService = dbService;		
			FilterIcon = FontHelper.FILTER_ON_ICON;
			AllUsers = new ObservableCollection<AppUser>();
		}

		///////////////////////////////////////////////////////////////////

		[RelayCommand]
		private void ClearFilter()
		{
			SearchText = string.Empty;
		}

		partial void OnSearchTextChanged(string value) => ApplySearch();

		private void ApplySearch()
		{
			AllUsers.Clear();
			var query = SearchText?.Trim().ToLower() ?? string.Empty;
			var filtered = string.IsNullOrEmpty(query)
				? _allUsers
				: _allUsers.Where(u =>
					(u.FirstName?.ToLower().Contains(query) ?? false) ||
					(u.LastName?.ToLower().Contains(query) ?? false) ||
					(u.UserEmail?.ToLower().Contains(query) ?? false));
			foreach (var user in filtered)
				AllUsers.Add(user);
		}

		[RelayCommand]
		private async Task MakeAdmin(AppUser user)
		{
			if (user.IsAdmin)
			{
				// Already admin — offer to revoke
				bool revoke = await Shell.Current.DisplayAlert(
					"Admin User",
					$"{user.FirstName} {user.LastName} is already an admin.\nRevoke their admin rights?",
					"Revoke", "Cancel");

				if (!revoke) return;

				try
				{
					await _dbService.RevokeAdminAsync(user.Id);
					user.IsAdmin = false;
					// Refresh the visible list so the badge disappears
					ApplySearch();
					await _alertService.ShowAlertAsync("HOBBYT", $"{user.FirstName} is no longer an admin.", "OK");
				}
				catch (Exception ex)
				{
					await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
				}
				return;
			}

			bool confirm = await Shell.Current.DisplayAlert(
				"Make Admin",
				$"Grant admin rights to {user.FirstName} {user.LastName}?",
				"Yes", "No");

			if (!confirm) return;

			try
			{
				await _dbService.SetToAdmin(user.Id);
				user.IsAdmin = true;
				ApplySearch();
				await _alertService.ShowAlertAsync("HOBBYT", $"{user.FirstName} is now an admin.", "OK");
			}
			catch (Exception ex)
			{
				await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
			}
		}

		[RelayCommand]
		private async Task NavigateToAccountPage()
		{
			if (SelectedUser != null)
			{
				Dictionary<string, object> param = new Dictionary<string, object>();
				param.Add("selectedUser", SelectedUser);
				await Shell.Current.GoToAsync("AccountView", param);
			}
			else
			{
				// Handle the case where user is null, if necessary
			}
		}

		private async Task SubscribeToDbUpdates()
		{
			if (_dbSubscription != null) CancelDbSubscription();

			_dbSubscription = (_dbService as FirebaseUsersRepository)!.SubscribeToUserChanges()
				.Subscribe(item =>
				{
					//Update UI on main thread
					//Shell.Current.Dispatcher.Dispatch(() =>
					MainThread.BeginInvokeOnMainThread(() =>
					{
						if (item.EventType == FirebaseEventType.InsertOrUpdate)
						{
							AddOrUpdateUser(item.Object);
						}
						else if (item.EventType == FirebaseEventType.Delete)
						{
							// משתמשים ב-Key למחיקה בטוחה
							RemoveUser(item.Key);
						}
						FillUsersList();
					});
				},
				ex => _appLogger.LogDebug($"Error: {ex.Message}"));
		}

		private void FillUsersList() => ApplySearch();

		private void AddOrUpdateUser(AppUser item)
		{
			//Check if user already exists in the list
			var index = _allUsers.FindIndex(u => u.Id == item.Id);

			if (index != -1) // המשתמש קיים - נחליף אותו במיקום שלו
			{
				_allUsers[index] = item;
			}
			else // משתמש חדש - נוסיף לרשימה
			{
				_allUsers.Add(item);
			}
		}

		private void RemoveUser(string userId)
		{
			//bool confirm = await Shell.Current.DisplayAlert("Firebase App", "Remove User?", "Yes","No");
			var item = _allUsers.Where(u => u.Id == userId).FirstOrDefault();
			if (item != null)
			{
				_allUsers.Remove(item);
			}
		}
		
		private void CancelDbSubscription()
		{
			_dbSubscription?.Dispose();
			_dbSubscription = null;
		}

		internal async void OnAppearing()
		{
			//Clear existing users list before subscribing to db updates
			_allUsers.Clear();
			await SubscribeToDbUpdates(); //Subscribe to db updates			
			SelectedUser = null!;
		}

		internal void OnDisappearing()
		{
			CancelDbSubscription();
		}
	}
}
