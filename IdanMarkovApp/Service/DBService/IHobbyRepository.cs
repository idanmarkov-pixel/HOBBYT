using IdanMarkovApp.Model;

namespace IdanMarkovApp.Service.DBService
{
    public interface IHobbyRepository
    {
        Task<string> CreateAsync(Hobby hobby);
        Task<List<Hobby>> GetUserHobbiesAsync(string userId);
        Task UpdateAsync(Hobby hobby);
        Task DeleteAsync(string userId, string hobbyId);
    }
}
