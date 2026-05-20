using Firebase.Database.Query;
using IdanMarkovApp.Model;

namespace IdanMarkovApp.Service.DBService.Firebase
{
    public class FirebasePublicHobbyRepository : FirebaseRealtimeService, IPublicHobbyRepository
    {
        private readonly IAppLogger _appLogger;

        public FirebasePublicHobbyRepository(IAppLogger appLogger)
        {
            _appLogger = appLogger;
        }

        public async Task<string> CreateAsync(Hobby hobby)
        {
            try
            {
                // Use the hobby's own Id as the key so we can find and delete it later
                await _firebaseClient!
                    .Child("public_hobbies")
                    .Child(hobby.Id)
                    .PutAsync(hobby);

                _appLogger.LogDebug($"Public hobby '{hobby.Name}' created.");
                return hobby.Id;
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"CreateAsync PublicHobby failed: {ex.Message}");
                throw new Exception("Publish hobby failed!");
            }
        }

        public async Task<List<Hobby>> GetAllAsync()
        {
            try
            {
                var hobbies = await _firebaseClient!
                    .Child("public_hobbies")
                    .OnceAsync<Hobby>();

                return hobbies.Select(h => h.Object).ToList();
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"GetAllAsync PublicHobbies failed: {ex.Message}");
                return new List<Hobby>();
            }
        }

        public async Task UpdateAsync(Hobby hobby)
        {
            try
            {
                await _firebaseClient!
                    .Child("public_hobbies")
                    .Child(hobby.Id)
                    .PutAsync(hobby);

                _appLogger.LogDebug($"Public hobby '{hobby.Name}' updated.");
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"UpdateAsync PublicHobby failed: {ex.Message}");
                throw new Exception("Update public hobby failed!");
            }
        }

        public async Task DeleteAsync(string hobbyId)
        {
            try
            {
                await _firebaseClient!
                    .Child("public_hobbies")
                    .Child(hobbyId)
                    .DeleteAsync();

                _appLogger.LogDebug($"Public hobby {hobbyId} removed.");
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"DeleteAsync PublicHobby failed: {ex.Message}");
                throw new Exception("Remove public hobby failed!");
            }
        }
    }
}
