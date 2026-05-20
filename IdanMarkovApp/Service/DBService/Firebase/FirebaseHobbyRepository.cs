using Firebase.Database.Query;
using IdanMarkovApp.Model;

namespace IdanMarkovApp.Service.DBService.Firebase
{
    public class FirebaseHobbyRepository : FirebaseRealtimeService, IHobbyRepository
    {
        private readonly IAppLogger _appLogger;

        public FirebaseHobbyRepository(IAppLogger appLogger)
        {
            _appLogger = appLogger;
        }

        public async Task<string> CreateAsync(Hobby hobby)
        {
            try
            {
                var result = await _firebaseClient!
                    .Child("hobbies")
                    .Child(hobby.UserId)
                    .PostAsync(hobby);

                string key = result.Key;
                hobby.Id = key;

                await _firebaseClient!
                    .Child("hobbies")
                    .Child(hobby.UserId)
                    .Child(key)
                    .PatchAsync(new { Id = key });

                _appLogger.LogDebug($"Hobby '{hobby.Name}' created with key {key}.");
                return key;
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"CreateAsync Hobby failed: {ex.Message}");
                throw new Exception("Create hobby failed!");
            }
        }

        public async Task<List<Hobby>> GetUserHobbiesAsync(string userId)
        {
            try
            {
                var hobbies = await _firebaseClient!
                    .Child("hobbies")
                    .Child(userId)
                    .OnceAsync<Hobby>();

                return hobbies.Select(h => h.Object).ToList();
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"GetUserHobbiesAsync failed: {ex.Message}");
                return new List<Hobby>();
            }
        }

        public async Task UpdateAsync(Hobby hobby)
        {
            try
            {
                await _firebaseClient!
                    .Child("hobbies")
                    .Child(hobby.UserId)
                    .Child(hobby.Id)
                    .PutAsync(hobby);

                _appLogger.LogDebug($"Hobby '{hobby.Name}' updated.");
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"UpdateAsync Hobby failed: {ex.Message}");
                throw new Exception("Update hobby failed!");
            }
        }

        public async Task DeleteAsync(string userId, string hobbyId)
        {
            try
            {
                await _firebaseClient!
                    .Child("hobbies")
                    .Child(userId)
                    .Child(hobbyId)
                    .DeleteAsync();

                _appLogger.LogDebug($"Hobby {hobbyId} deleted.");
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"DeleteAsync Hobby failed: {ex.Message}");
                throw new Exception("Delete hobby failed!");
            }
        }
    }
}
