using IdentityService.Data;
using IdentityService.Models;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Repositories
{
    public class IdentityRepository : IIdentityRepository
    {
        private readonly IdentityDbContext _context;

        public IdentityRepository(IdentityDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<User>> GetAllUsersAsync() =>
        await _context.Users.AsNoTracking().ToListAsync();

        public async Task<User?> GetUserByIdAsync(int id) =>
            await _context.Users.Include(u => u.PartnerApiKeys).FirstOrDefaultAsync(u => u.Id == id);

        public async Task<User?> GetUserByUsernameAsync(string username) =>
            await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

        public async Task AddUserAsync(User user) =>
            await _context.Users.AddAsync(user);

        public void UpdateUser(User user) =>
            _context.Users.Update(user);

        public void DeleteUser(User user) =>
            _context.Users.Remove(user);

        public async Task<IEnumerable<PartnerApiKey>> GetApiKeysByUserIdAsync(int userId) =>
            await _context.PartnerApiKeys.AsNoTracking().Where(k => k.UserId == userId).ToListAsync();

        public async Task<PartnerApiKey?> GetApiKeyByIdAsync(int id) =>
            await _context.PartnerApiKeys.FirstOrDefaultAsync(k => k.Id == id);

        public async Task<PartnerApiKey?> GetApiKeyByHashAsync(string hashedKey) =>
            await _context.PartnerApiKeys.FirstOrDefaultAsync(k => k.HashedKey == hashedKey);

        public async Task AddApiKeyAsync(PartnerApiKey apiKey) =>
        await _context.PartnerApiKeys.AddAsync(apiKey);

        public void UpdateApiKey(PartnerApiKey apiKey) =>
            _context.PartnerApiKeys.Update(apiKey);

        public void DeleteApiKey(PartnerApiKey apiKey) =>
            _context.PartnerApiKeys.Remove(apiKey);

        public async Task<bool> SaveChangesAsync() =>
            await _context.SaveChangesAsync() > 0;
    }
}
