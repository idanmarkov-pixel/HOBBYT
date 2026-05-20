using Firebase.Database.Query;
using IdanMarkovApp.Model;

namespace IdanMarkovApp.Service.DBService.Firebase
{
    public class FirebaseSessionRepository : FirebaseRealtimeService, ISessionRepository
    {
        private readonly IAppLogger _appLogger;

        public FirebaseSessionRepository(IAppLogger appLogger)
        {
            _appLogger = appLogger;
        }

        public async Task<string> LogSessionAsync(HobbySession session)
        {
            try
            {
                var result = await _firebaseClient!
                    .Child("sessions")
                    .Child(session.UserId)
                    .Child(session.HobbyId)
                    .PostAsync(session);

                string key = result.Key;
                session.Id = key;

                await _firebaseClient!
                    .Child("sessions")
                    .Child(session.UserId)
                    .Child(session.HobbyId)
                    .Child(key)
                    .PatchAsync(new { Id = key });

                _appLogger.LogDebug($"Session logged for hobby {session.HobbyId} on {session.Date}.");
                return key;
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"LogSessionAsync failed: {ex.Message}");
                throw new Exception("Log session failed!");
            }
        }

        public async Task<List<HobbySession>> GetSessionsForHobbyAsync(string userId, string hobbyId)
        {
            try
            {
                var sessions = await _firebaseClient!
                    .Child("sessions")
                    .Child(userId)
                    .Child(hobbyId)
                    .OnceAsync<HobbySession>();

                return sessions.Select(s => s.Object).ToList();
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"GetSessionsForHobbyAsync failed: {ex.Message}");
                return new List<HobbySession>();
            }
        }

        public async Task<List<HobbySession>> GetAllUserSessionsAsync(string userId)
        {
            try
            {
                // Sessions are stored as /sessions/{userId}/{hobbyId}/{sessionId}
                // We fetch all children under the userId node, then flatten
                var hobbyNodes = await _firebaseClient!
                    .Child("sessions")
                    .Child(userId)
                    .OnceAsync<Dictionary<string, HobbySession>>();

                var allSessions = new List<HobbySession>();
                foreach (var node in hobbyNodes)
                {
                    if (node.Object != null)
                        allSessions.AddRange(node.Object.Values);
                }
                return allSessions;
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"GetAllUserSessionsAsync failed: {ex.Message}");
                return new List<HobbySession>();
            }
        }

        public async Task UpdateSessionAsync(HobbySession session)
        {
            try
            {
                await _firebaseClient!
                    .Child("sessions")
                    .Child(session.UserId)
                    .Child(session.HobbyId)
                    .Child(session.Id)
                    .PutAsync(session);

                _appLogger.LogDebug($"Session {session.Id} updated.");
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"UpdateSessionAsync failed: {ex.Message}");
                throw new Exception("Update session failed!");
            }
        }

        public async Task DeleteSessionAsync(string userId, string hobbyId, string sessionId)
        {
            try
            {
                await _firebaseClient!
                    .Child("sessions")
                    .Child(userId)
                    .Child(hobbyId)
                    .Child(sessionId)
                    .DeleteAsync();

                _appLogger.LogDebug($"Session {sessionId} deleted.");
            }
            catch (Exception ex)
            {
                _appLogger.LogDebug($"DeleteSessionAsync failed: {ex.Message}");
                throw new Exception("Delete session failed!");
            }
        }
    }
}
