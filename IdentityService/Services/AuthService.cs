using IdentityService.DTOs;
using IdentityService.Models;
using IdentityService.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace IdentityService.Services
{
    /*
     * Features: password hashing (SHA-256), JWT tokenisation, 2FA, user management, API key management
     */
    public class AuthService : IAuthService
    {
        private readonly IIdentityRepository _repository;
        private readonly IConfiguration _configuration;
        private readonly PasswordHasher<User> _passwordHasher = new();

        public AuthService(IIdentityRepository repository, IConfiguration configuration)
        {
            _repository = repository;
            _configuration = configuration;
        }

        public async Task<(RegisterResponseDto? Result, string? Error)> RegisterAsync(RegisterUserDto dto)
        {
            var existing = await _repository.GetUserByUsernameAsync(dto.Username);
            if (existing != null)
                return (null, "Username is already taken.");

            var secretKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(20));

            var user = new User
            {
                Username = dto.Username,
                Role = dto.Role,
                Is2faEnabled = dto.Is2faEnabled,
                SecretKey = secretKey
            };
            user.HashedPassword = _passwordHasher.HashPassword(user, dto.Password);

            await _repository.AddUserAsync(user);
            await _repository.SaveChangesAsync();

            var response = new RegisterResponseDto(
                user.Id,
                user.Username,
                user.Role,
                user.Is2faEnabled,
                user.Is2faEnabled ? user.SecretKey : null
            );

            return (response, null);
        }

        public async Task<(AuthTokenResponseDto? Result, string? Error)> LoginAsync(LoginDto dto)
        {
            var user = await _repository.GetUserByUsernameAsync(dto.Username);
            if (user == null)
                return (null, "Invalid username or password.");

            var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.HashedPassword, dto.Password);
            if (verifyResult == PasswordVerificationResult.Failed)
                return (null, "Invalid username or password.");

            if (user.Is2faEnabled)
            {
                // extract the first 6 characters of the SHA-256 hash of the secret key for Postman testing
                var expectedCode = ComputeSha256(user.SecretKey)[..6].ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(dto.TwoFactorCode) ||
                    !string.Equals(dto.TwoFactorCode.Trim(), expectedCode, StringComparison.OrdinalIgnoreCase))
                {
                    return (null, "Valid 2FA verification code is required.");
                }
            }

            var expiresAt = DateTime.UtcNow.AddHours(4); //could minimise.
            var token = GenerateJwtToken(user, expiresAt);

            var userDto = new UserResponseDto(user.Id, user.Username, user.Role, user.Is2faEnabled);
            return (new AuthTokenResponseDto(token, expiresAt, userDto), null);
        }

        public async Task<IEnumerable<ApiKeyResponseDto>> GetUserApiKeysAsync(int userId)
        {
            var keys = await _repository.GetApiKeysByUserIdAsync(userId);
            return keys.Select(k => new ApiKeyResponseDto(k.Id, k.PartnerName, k.IsRevoked, k.ExpiresAt, k.UserId));
        }

        public async Task<bool> UpdateApiKeyAsync(int keyId, int userId, UpdateApiKeyDto dto)
        {
            var key = await _repository.GetApiKeyByIdAsync(keyId);
            if (key is null || key.UserId != userId) return false;

            key.PartnerName = dto.PartnerName;
            key.IsRevoked = dto.IsRevoked;
            _repository.UpdateApiKey(key);
            return await _repository.SaveChangesAsync();
        }

        public async Task<IEnumerable<UserResponseDto>> GetAllUsersAsync()
        {
            var users = await _repository.GetAllUsersAsync();
            return users.Select(u => new UserResponseDto(u.Id, u.Username, u.Role, u.Is2faEnabled));
        }

        public async Task<UserResponseDto?> GetUserByIdAsync(int id)
        {
            var user = await _repository.GetUserByIdAsync(id);
            return user == null ? null : new UserResponseDto(user.Id, user.Username, user.Role, user.Is2faEnabled);
        }

        public async Task<bool> UpdateUserAsync(int id, UpdateUserDto dto)
        {
            var user = await _repository.GetUserByIdAsync(id);
            if (user == null) return false;

            user.Role = dto.Role;
            user.Is2faEnabled = dto.Is2faEnabled;
            _repository.UpdateUser(user);
            return await _repository.SaveChangesAsync();
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            var user = await _repository.GetUserByIdAsync(id);
            if (user == null) return false;

            _repository.DeleteUser(user);
            return await _repository.SaveChangesAsync();
        }

        public async Task<ApiKeyCreatedResponseDto?> CreateApiKeyAsync(int userId, CreateApiKeyDto dto)
        {
            var user = await _repository.GetUserByIdAsync(userId);
            if (user == null) return null;

            var rawKey = $"fp_live_{Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant()}";
            var hashedKey = ComputeSha256(rawKey);
            var expiresAt = DateTime.UtcNow.AddDays(dto.ExpiresInDays);

            var entity = new PartnerApiKey
            {
                PartnerName = dto.PartnerName,
                HashedKey = hashedKey,
                IsRevoked = false,
                ExpiresAt = expiresAt,
                UserId = userId
            };

            await _repository.AddApiKeyAsync(entity);
            await _repository.SaveChangesAsync();

            return new ApiKeyCreatedResponseDto(entity.Id, entity.PartnerName, rawKey, entity.ExpiresAt);
        }

        public async Task<bool> DeleteApiKeyAsync(int keyId, int userId)
        {
            var key = await _repository.GetApiKeyByIdAsync(keyId);
            if (key == null || key.UserId != userId) return false;

            _repository.DeleteApiKey(key);
            return await _repository.SaveChangesAsync();
        }

        public async Task<bool> ValidateApiKeyAsync(string rawApiKey)
        {
            if (string.IsNullOrWhiteSpace(rawApiKey)) return false;

            var hashed = ComputeSha256(rawApiKey);
            var record = await _repository.GetApiKeyByHashAsync(hashed);

            return record != null && !record.IsRevoked && record.ExpiresAt > DateTime.UtcNow;
        }
        // helpers:

        private string GenerateJwtToken(User user, DateTime expiresAt)
        {
            var jwtKey = _configuration["Jwt:Key"]!;
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string ComputeSha256(string input)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
