using IdanMarkovApp.Model;

namespace IdanMarkovApp.Service.DBService
{
    public interface IPublicHobbyRepository
    {
        Task<string> CreateAsync(Hobby hobby);
        Task<List<Hobby>> GetAllAsync();
        Task UpdateAsync(Hobby hobby);
        Task DeleteAsync(string hobbyId);
    }
}
