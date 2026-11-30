using IdentityService.Models;

namespace IdentityService.Repositories
{
    public interface IIdentityRepository
    {
        //User model CRUD
        Task<IEnumerable<User>> GetAllUsersAsync();
        Task<User?> GetUserByIdAsync(int id);
        Task<User?> GetUserByUsernameAsync(string username);
        Task AddUserAsync(User user);
        void UpdateUser(User user);
        void DeleteUser(User user);

        //PartnerApiKey model CRUD
        Task<IEnumerable<PartnerApiKey>> GetApiKeysByUserIdAsync(int userId);
        Task<PartnerApiKey?> GetApiKeyByIdAsync(int id);
        Task<PartnerApiKey?> GetApiKeyByHashAsync(string hashedKey);
        Task AddApiKeyAsync(PartnerApiKey apiKey);
        void UpdateApiKey(PartnerApiKey apiKey);
        void DeleteApiKey(PartnerApiKey apiKey);

        Task<bool> SaveChangesAsync();
    }
}
