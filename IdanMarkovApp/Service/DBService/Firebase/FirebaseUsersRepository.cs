using Firebase.Auth;
using Firebase.Database;
using Firebase.Database.Query;
using Firebase.Database.Streaming;
using IdanMarkovApp.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IdanMarkovApp.Service.DBService.Firebase
{
	public class FirebaseUsersRepository : FirebaseRealtimeService, IAppUserRepository
	{
		private IAuthService _authService;		
		private IAppLogger _appLogger;

		public FirebaseUsersRepository(IAuthService authService, IAppLogger appLogger)
		{
			_authService = authService;
			_appLogger = appLogger;
		}

		public async Task<AppUser> SignInAsync(string userEmail, string userPassword)
		{
			try
			{
				string userId = await _authService.SignIn(userEmail, userPassword);
				AppUser appUser = await GetUserByIdAsync(userId);
				_appLogger.LogDebug($"FirebaseUsersRepository {userEmail} SignIn successfully");
				return appUser;
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"FirebaseUsersRepository SignIn failed: {ex.Message}");
				// Pass through recognisable errors unchanged
				if (ex.Message.Contains("Incorrect email or password") ||
				    ex.Message == "EMAIL_NOT_VERIFIED" ||
				    ex.Message.Contains("User profile not found"))
					throw new Exception(ex.Message);

				throw new Exception("Sign in failed. Please try again.");
			}
		}
		public async Task<string> CreateAsync(AppUser appUser)
		{
			try
			{
				string userId = await _authService.CreateAuth(appUser.UserEmail!, appUser.UserPassword!);
				appUser.Id = userId;
				await RegisterAppUser(appUser);
				_appLogger.LogDebug($"FirebaseUsersRepository {appUser.UserEmail} SignUp successfully");
				return userId;
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"FirebaseUsersRepository SignIn failed: {ex.Message}");
				if (!ex.Message.Contains("RealTimeDB"))
					throw new Exception(ex.Message);

				throw new Exception("SignUp new user failed!");
			}
		}
		public async Task DeleteAsync(AppUser appUser)
		{
			try
			{
				//1 Delete user data from Firebase Auth module
				await _authService.RemoveAuth(appUser.UserEmail!, appUser.UserPassword!);

				//2 Delete user data from Realtime Database
				await _firebaseClient!
					.Child("users")
					.Child(appUser.Id)
					.DeleteAsync();
				_appLogger.LogDebug($"FirebaseUsersRepository Delete User {appUser.UserEmail} successfully.");
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"FirebaseUsersRepository Delete User {appUser.UserEmail} failed: {ex.Message}");
				throw new Exception("Delete user failed!");
			}
		}
		public List<AppUser> GetAllAsync()
		{
			throw new NotImplementedException();
		}
		public async Task<AppUser> GetUserByIdAsync(string userId)
		{
			string errorMessage = string.Empty;
			try
			{
				var user = await _firebaseClient!
					.Child("users")
					.Child(userId)
					.OnceSingleAsync<AppUser>();

				if (user == null)
					throw new Exception("User profile not found. Please contact support.");

				return user;
			}
			catch (FirebaseException ex)
			{
				if (ex.Message.Contains("401") || ex.Message.Contains("Permission denied"))
				{
					errorMessage = "GetUserByIdAsync failed: Permissions denied!";
				}
				else if (ex.Message.Contains("404"))
				{
					errorMessage = "GetUserByIdAsync failed: Wrong db path!";
				}
				else
				{
					errorMessage = "GetUserByIdAsync failed: Unknown exception!";
				}

				_appLogger.LogDebug($"FirebaseUsersRepository {errorMessage}");
				throw new Exception(errorMessage);
			}
			catch (Exception ex)
			{			
				throw new Exception($"FirebaseUsersRepository GetUserByIdAsync failed! {ex.Message}");
			}

			//var users = await  
			//.Child("Users")
			//.OrderBy("Id")
			//.EqualTo(userId)
			//.OnceAsync<AppUser>();

			//	להגדיר ב-Firebase Console תחת לשונית Rules אינדקס לשדה Id:
			//			{
			//				"rules": {
			//					"Users": {
			//						".indexOn": ["Id"]
			//					}
			//				}
			//			}	

			// מדפיס את תוכן התשובה מהשרת - כאן תראה את הסיבה האמיתית
			//Debug.WriteLine($"Database Error Content: {ex.ResponseContent}");
			//Debug.WriteLine($"Database Error Message: {ex.Message}");

			//string userMessage = "אירעה שגיאה בתקשורת עם בסיס הנתונים.";

			//if (ex.Message.Contains("401") || ex.ResponseContent.Contains("Permission denied"))
			//{
			//	userMessage = "אין לך הרשאות לבצע את הפעולה הזו (בדוק את ה-Rules).";
			//}
			//else if (ex.Message.Contains("404"))
			//{
			//	userMessage = "הנתיב בבסיס הנתונים לא נמצא.";
			//}
		}
		public async Task UpdateAsync(AppUser appUser)
		{
			try
			{
				await _firebaseClient!
					.Child("users")
					.Child(appUser.Id)
					.PatchAsync(new {
						FirstName   = appUser.FirstName,
						LastName    = appUser.LastName,
						UserMobile  = appUser.UserMobile,
						ImageBase64 = appUser.ImageBase64
					});

				_appLogger.LogDebug($"Update user {appUser.UserEmail} details successfully.");
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"Error updating user details: {ex.Message}");
				throw new Exception("Update failed!");
			}
		}
		public async Task RegisterAppUser(AppUser appUser)
		{
			try
			{
				await _firebaseClient!
			   .Child("users")
			   .Child(appUser.Id)
			   .PutAsync(new AppUser()
			   {
				   Id = appUser.Id,
				   FirstName = appUser.FirstName,
				   LastName = appUser.LastName,
				   UserEmail = appUser.UserEmail,
				   UserPassword = appUser.UserPassword,
				   UserMobile = appUser.UserMobile,
				   RegDate = appUser.RegDate,
				   UBDate = appUser.UBDate,
				   IsAdmin = appUser.IsAdmin
			   });				
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"RealTimeDB SignUp failed: {ex.Message}");
				throw new Exception("RealTimeDB add new user failed");
			}
		}
		public async Task SetToAdmin(string userId)
		{
			try
			{
				await _firebaseClient!
					.Child("users")
					.Child(userId)
					.PatchAsync(new { IsAdmin = true }); // שולח רק את השדה הזה

				_appLogger.LogDebug("User admin status updated successfully.");
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"Error updating field: {ex.Message}");
				throw new Exception("SetToAdmin failed!");
			}
		}

		public async Task RevokeAdminAsync(string userId)
		{
			try
			{
				await _firebaseClient!
					.Child("users")
					.Child(userId)
					.PatchAsync(new { IsAdmin = false });

				_appLogger.LogDebug("User admin rights revoked successfully.");
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"Error revoking admin: {ex.Message}");
				throw new Exception("RevokeAdmin failed!");
			}
		}
		public async Task<List<AppUser>> GetAllUserAsync()
		{
			try
			{
				var users = await _firebaseClient!
					.Child("users")
					.OnceAsync<AppUser>();

				//users - collection of Firebase objects => Convert to List<AppUser>
				return users.Select(u => new AppUser()
				{
					Id = u.Object.Id,
					FirstName = u.Object.FirstName,
					LastName = u.Object.LastName,
					UserEmail = u.Object.UserEmail,
					UserPassword = u.Object.UserPassword,
					RegDate = u.Object.RegDate,
					UBDate = u.Object.UBDate,
					IsAdmin = u.Object.IsAdmin
				}).ToList();
			}
			catch (FirebaseException ex)
			{
				_appLogger.LogDebug($"GetAllUsers failed: {ex.Message}");
				return new List<AppUser>();
			}
		}
		public IObservable<FirebaseEvent<AppUser>> SubscribeToUserChanges()
		{
			try
			{
				return _firebaseClient!
				.Child("users")
				.AsObservable<AppUser>();
				//.ObserveOn(System.Reactive.Concurrency.Scheduler.Default);
			}
			catch (Exception ex)
			{
				_appLogger.LogError("SubscribeToUserChanges failed: " + ex.Message);
				throw new Exception("SubscribeToUserChanges failed!");
			}
			
		}
	}
}
