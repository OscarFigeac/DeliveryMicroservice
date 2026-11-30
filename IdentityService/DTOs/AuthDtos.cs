using System.ComponentModel.DataAnnotations;
using IdentityService.Models;

namespace IdentityService.DTOs
{
    /*
     * Reference: https://learn.microsoft.com/en-us/aspnet/web-api/overview/data/using-web-api-with-entity-framework/part-5
     */
    public record RegisterUserDto(
        [Required, MinLength(3), MaxLength(50)] string Username,
        [Required, MinLength(6)] string Password, //add more checks later if u have time
        [Required] UserRole Role,
        bool Is2faEnabled = false //flag flag flag flag
    );

    public record LoginDto(
        [Required] string Username,
        [Required] string Password,
        string? TwoFactorCode = null
    );

    public record UpdateUserDto(
        [Required] UserRole Role,
        bool Is2faEnabled
    );

    public record UserResponseDto(
        int Id,
        string Username,
        UserRole Role,
        bool Is2faEnabled
    );

    public record RegisterResponseDto(
        int Id,
        string Username,
        UserRole Role,
        bool Is2faEnabled,
        string? SetupSecretKey
    );

    public record AuthTokenResponseDto(
        string Token,
        DateTime ExpiresAt,
        UserResponseDto User
    );

    public record CreateApiKeyDto(
        [Required, MaxLength(100)] string PartnerName,
        [Range(1, 365)] int ExpiresInDays = 90
    );

    public record UpdateApiKeyDto(
        [Required, MaxLength(100)] string PartnerName,
        bool IsRevoked
    );

    public record ApiKeyCreatedResponseDto(
        int Id,
        string PartnerName,
        string RawApiKey, //only displayed once; persisted HashedKey in db
        DateTime ExpiresAt
    );

    public record ApiKeyResponseDto(
        int Id,
        string PartnerName,
        bool IsRevoked,
        DateTime ExpiresAt,
        int UserId
    );
}
