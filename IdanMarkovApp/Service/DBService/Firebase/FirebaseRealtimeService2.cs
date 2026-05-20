using Firebase.Auth;
using Firebase.Auth.Providers;
using Firebase.Auth.Repository;
using Firebase.Database;
using Firebase.Database.Query;
using Firebase.Database.Streaming;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service.DBService.Firebase;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Threading.Tasks;

namespace IdanMarkovApp.Service.DBService.Firebase
{
	public class FirebaseRealtimeService2
	{
		private FirebaseAuthClient? _authClient;
		private FirebaseClient? _firebaseClient;
		private IAppLogger _appLogger;

		public FirebaseRealtimeService2(IAppLogger appLogger)
		{
			_appLogger = appLogger;

			// Fail fast with a clear message if FirebaseConfig.cs hasn't been filled in.
			FirebaseConfig.EnsureConfigured();

			// Initialize Firebase Authentication Client.
			// Credentials live in Service/DBService/Firebase/FirebaseConfig.cs
			var config = new FirebaseAuthConfig()
			{
				ApiKey = FirebaseConfig.ApiKey,
				AuthDomain = FirebaseConfig.AuthDomain,
				Providers = new FirebaseAuthProvider[]
					{
						new EmailProvider()
					},
			};
			_authClient = new FirebaseAuthClient(config);

			// Initialize Firebase Realtime Database Client
			_firebaseClient = new FirebaseClient(FirebaseConfig.DatabaseUrl);
		}

		public async Task<AppUser?> SignIn(string userEmail, string userPassword)
		{
			string errorMessage = string.Empty;

			try
			{
				await _authClient!.SignInWithEmailAndPasswordAsync(userEmail, userPassword);
				AppUser? appUser = await GetUserData(_authClient.User.Uid);
				return appUser;
			}
			catch (FirebaseAuthException ex)
			{
				if (ex.Message.Contains("INVALID_LOGIN_CREDENTIALS"))
				{
					errorMessage = "Incorrect email or password!";
				}
				else
				{
					errorMessage = "Unknown exception!";
				}

				_appLogger.LogDebug($"SignIn failed: {userEmail} {userPassword}, {errorMessage}");
				throw new Exception(errorMessage);
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"SignIn failed: {userEmail} {userPassword}, {ex.Message}");
				throw new Exception($"SignIn failed!");
			}
		}

		public async Task<string?> CreateUserAuth(string userEmail, string userPassword)
		{
			try
			{
				await _authClient!.CreateUserWithEmailAndPasswordAsync(userEmail, userPassword);
				_appLogger.LogDebug($"AppUser Auth {userEmail} created successfully");
				return _authClient.User.Uid;
			}
			catch (FirebaseAuthException ex)
			{
				_appLogger.LogDebug($"{ex.Message}");

				string errorMessage = string.Empty;

				if (ex.Message.Contains("INVALID_EMAIL"))
				{
					errorMessage = "Invalid email or password";
				}
				if (ex.Message.Contains("EMAIL_EXISTS"))
				{
					errorMessage = "Invalid email or password";
				}
				if (ex.Message.Contains("WEAK_PASSWORD"))
				{
					errorMessage = "Invalid email or password";
				}

				return null;
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"CreateUserAuth failed: {ex.Message}");
				return "Error: SignUp new user failed!";
			}
		}

		public async Task<AppUser?> GetUserData(string userId)
		{
			string errorMessage = string.Empty;
			try
			{
				var user = await _firebaseClient!
					.Child("users")
					.Child(userId)
					.OnceSingleAsync<AppUser>();

				return user;
			}
			catch (FirebaseException ex)
			{
				if (ex.Message.Contains("401") || ex.Message.Contains("Permission denied"))
				{
					errorMessage = "Permissions denied!";
				}
				else if (ex.Message.Contains("404"))
				{
					errorMessage = "Wrong db path!";
				}
				else
				{
					errorMessage = "Unknown exception!";
				}

				_appLogger.LogDebug($"GetUserData failed: {errorMessage}");
				throw new Exception(errorMessage);
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"GetUserData failed: {ex.Message}");
				throw new Exception("GetUserData failed");
			}
		}

		public async Task<bool> UpdateUser(AppUser user)
		{
			try
			{
				await _firebaseClient!
					.Child("Users")
					.Child(user.Id)
					.PatchAsync(new { UBDate = user.UBDate });

				return true;
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"RealTimeDB update user fail: {ex.Message}");
				return false;
			}
		}

		public async Task<bool> RegisterAppUser(AppUser appUser)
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
						RegDate = appUser.RegDate,
						UBDate = appUser.UBDate,
						IsAdmin = appUser.IsAdmin
					});

				return true;
			}
			catch (FirebaseException ex)
			{
				_appLogger.LogDebug($"RealTimeDB create new user fail: {ex.Message}");
				return false;
			}
			catch (Exception ex)
			{
				_appLogger.LogDebug($"RegisterAppUser failed: {ex.Message}");
				return false;
			}
		}

		public async Task<List<AppUser>> GetAllUserAsync()
		{
			try
			{
				var users = await _firebaseClient!
					.Child("users")
					.OnceAsync<AppUser>();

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

		public async Task<bool> DeleteAppUser(string userId)
		{
			try
			{
				var toDeleteUser = (await _firebaseClient!
					.Child("Users")
					.OnceAsync<AppUser>())
					.FirstOrDefault(u => u.Object.Id == userId);

				if (toDeleteUser != null)
				{
					await _firebaseClient!
						.Child("Users")
						.Child(toDeleteUser.Key!)
						.DeleteAsync();
					return true;
				}
				return false;
			}
			catch (FirebaseException ex)
			{
				_appLogger.LogDebug($"DeleteAppUser failed: {ex.Message}");
				return false;
			}
		}

		public IObservable<FirebaseEvent<AppUser>> SubscribeToUserChanges()
		{
			return _firebaseClient!
				.Child("users")
				.AsObservable<AppUser>();
		}
	}
}
