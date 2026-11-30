using IdentityService.DTOs;

namespace IdentityService.Services
{
    public interface IAuthService
    {
        //User management and auth
        Task<(RegisterResponseDto? Result, string? Error)> RegisterAsync(RegisterUserDto dto);
        Task<(AuthTokenResponseDto? Result, string? Error)> LoginAsync(LoginDto dto);
        Task<IEnumerable<UserResponseDto>> GetAllUsersAsync();
        Task<UserResponseDto?> GetUserByIdAsync(int id);
        Task<bool> UpdateUserAsync(int id, UpdateUserDto dto);
        Task<bool> DeleteUserAsync(int id);

        //Api key management
        Task<ApiKeyCreatedResponseDto?> CreateApiKeyAsync(int userId, CreateApiKeyDto dto);
        Task<IEnumerable<ApiKeyResponseDto>> GetUserApiKeysAsync(int userId);
        Task<bool> UpdateApiKeyAsync(int keyId, int userId, UpdateApiKeyDto dto);
        Task<bool> DeleteApiKeyAsync(int keyId, int userId);
        Task<bool> ValidateApiKeyAsync(string rawApiKey);
    }
}
