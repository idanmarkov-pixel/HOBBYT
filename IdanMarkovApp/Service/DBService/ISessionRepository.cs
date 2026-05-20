using IdanMarkovApp.Model;

namespace IdanMarkovApp.Service.DBService
{
    public interface ISessionRepository
    {
        Task<string> LogSessionAsync(HobbySession session);
        Task<List<HobbySession>> GetSessionsForHobbyAsync(string userId, string hobbyId);
        Task<List<HobbySession>> GetAllUserSessionsAsync(string userId);
        Task UpdateSessionAsync(HobbySession session);
        Task DeleteSessionAsync(string userId, string hobbyId, string sessionId);
    }
}
