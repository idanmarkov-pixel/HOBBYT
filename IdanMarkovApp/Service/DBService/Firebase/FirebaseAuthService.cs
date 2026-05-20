using Firebase.Auth;
using Firebase.Auth.Providers;
using IdanMarkovApp.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace IdanMarkovApp.Service.DBService.Firebase
{
	internal class FirebaseAuthService : IAuthService
	{
		private FirebaseAuthClient? _authClient;
		private IAppLogger _logger;
		private const string ApiKey = "AIzaSyCvMm49VD7H6FvdrVmRM17GYLHlZfThgrU";
		private static readonly HttpClient _http = new HttpClient();

		public FirebaseAuthService(IAppLogger logger)
		{
			_logger = logger;

			// Fail fast with a clear message if FirebaseConfig.cs hasn't been filled in.
			FirebaseConfig.EnsureConfigured();

			// Initialize Firebase Authentication Client.
			// Credentials live in Service/DBService/Firebase/FirebaseConfig.cs
			var config = new FirebaseAuthConfig()
			{
				ApiKey = ApiKey,

                AuthDomain = "hobbyt-d85cd.firebaseapp.com",
				Providers = new FirebaseAuthProvider[]
					{
						new EmailProvider()
					},
			};
			_authClient = new FirebaseAuthClient(config);
			_logger = logger;
		}

		/// <summary>
		/// Sends a verification email via the Firebase Auth REST API.
		/// FirebaseAuthentication.net 4.1.0 does not expose SendEmailVerificationAsync,
		/// so we call identitytoolkit directly.
		/// </summary>
		private async Task SendVerificationEmailViaRestAsync()
		{
			try
			{
				var idToken = await _authClient!.User.GetIdTokenAsync(false);
				var body = JsonSerializer.Serialize(new { requestType = "VERIFY_EMAIL", idToken });
				var content = new StringContent(body, Encoding.UTF8, "application/json");
				await _http.PostAsync(
					$"https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key={ApiKey}",
					content);
			}
			catch (Exception ex)
			{
				_logger.LogDebug($"SendVerificationEmailViaRestAsync failed (non-fatal): {ex.Message}");
				// Non-fatal — user can request another link on sign-in
			}
		}

		public async Task<string> SignIn(string userEmail, string userPassword)
		{
			string errorMessage = string.Empty;
			try
			{
				await _authClient!.SignInWithEmailAndPasswordAsync(userEmail, userPassword);

				// Block unverified users and send them a fresh link
				if (!_authClient.User.Info.IsEmailVerified)
				{
					await SendVerificationEmailViaRestAsync();
					_logger.LogDebug($"SignIn blocked — email not verified: {userEmail}");
					throw new Exception("EMAIL_NOT_VERIFIED");
				}

				return _authClient.User.Info.Uid;
			}
			catch (FirebaseAuthException ex)
			{
				if (ex.Message.Contains("INVALID_LOGIN_CREDENTIALS"))
				{
					errorMessage = "Incorrect email or password!";
					_logger.LogDebug($" SignInAuth failed: {userEmail} {userPassword}, {errorMessage}");
				}
				else
				{
					errorMessage = "SignInAuth failed: Unknown exception!";
					_logger.LogDebug($"SignInAuth failed: {userEmail} {userPassword}, Unknown exception!");
				}
				throw new Exception(errorMessage);
			}
			catch (Exception ex)
			{
				_logger.LogDebug($"SignInAuth failed: {userEmail} {userPassword}, {ex.Message}");
				throw new Exception("SignIn failed!");
			}
		}

		public async Task<string> CreateAuth(string userEmail, string userPassword)
		{
			try
			{
				await _authClient!.CreateUserWithEmailAndPasswordAsync(userEmail, userPassword);
				// Send verification email immediately after account creation
				await SendVerificationEmailViaRestAsync();
				_logger.LogDebug($"AppUser Auth {userEmail} created successfully, verification email sent");
				return _authClient.User.Uid;
			}
			catch (FirebaseAuthException ex)
			{
				string errorMessage = string.Empty;

				if (ex.Message.Contains("INVALID_EMAIL"))
				{
					errorMessage = "Invalid email adress!";
				}
				if (ex.Message.Contains("EMAIL_EXISTS"))
				{
					errorMessage = "This email already exists!";
				}
				if (ex.Message.Contains("WEAK_PASSWORD"))
				{
					errorMessage = "Weak password!";
				}

				_logger.LogDebug($"CreateUserAuth failed: {ex.Message}");
				throw new Exception(errorMessage);
			}
			catch (Exception ex)
			{
				_logger.LogDebug($"CreateUserAuth failed: {ex.Message}");
				return "SignUp new user failed!";
			}
		}

		public async Task RemoveAuth(string userEmail, string userPassword)
		{
			try
			{
				await _authClient!.SignInWithEmailAndPasswordAsync(userEmail, userPassword);
				await _authClient.User.DeleteAsync();
				await _authClient!.SignInWithEmailAndPasswordAsync(
					(App.Current as App)!.CurrentUser!.UserEmail,
					(App.Current as App)!.CurrentUser!.UserPassword);

				_logger.LogDebug($"User {userEmail} removed from Auth successfully");
			}
			catch (Exception ex)
			{
				_logger.LogDebug($"Remove user {userEmail} from Auth failed: {ex.Message}");
				throw new Exception("Remove user from Auth failed!");
			}
		}

		public async Task SignOut()
		{
			throw new NotImplementedException();
		}

		public async Task ResetPasswordAsync(string email)
		{
			try
			{
				await _authClient!.ResetEmailPasswordAsync(email.Trim());
				_logger.LogDebug($"Password reset email sent to {email}");
			}
			catch (Exception ex)
			{
				_logger.LogDebug($"Reset password failed for {email}: {ex.Message}");
				throw new Exception("Could not send reset email. Please check the address and try again.");
			}
		}
	}
}
