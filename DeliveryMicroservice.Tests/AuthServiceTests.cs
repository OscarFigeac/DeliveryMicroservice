using System.Security.Cryptography;
using System.Text;
using IdentityService.DTOs;
using IdentityService.Models;
using IdentityService.Repositories;
using IdentityService.Services;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace DeliveryMicroservices.Tests;

public class AuthServiceTests
{
    private readonly Mock<IIdentityRepository> _repoMock;
    private readonly IConfiguration _configuration;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _repoMock = new Mock<IIdentityRepository>();
        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "DeliveryMicroservices_SecretKey_2026*",
                ["Jwt:Issuer"] = "DeliveryMicroservices.Identity",
                ["Jwt:Audience"] = "DeliveryMicroservices.Clients"
            })
            .Build();

        _sut = new AuthService(_repoMock.Object, _configuration);
    }

    [Fact]
    public async Task RegisterAsync_WithUniqueUsername_HashesPasswordAndReturnsDto()
    {
        var dto = new RegisterUserDto("dispatcher1", "Password123!", UserRole.Dispatcher, Is2faEnabled: false);
        User? persistedUser = null;

        _repoMock.Setup(r => r.GetUserByUsernameAsync("dispatcher1"))
            .ReturnsAsync((User?)null);
        _repoMock.Setup(r => r.AddUserAsync(It.IsAny<User>()))
            .Callback<User>(u => persistedUser = u)
            .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var (result, error) = await _sut.RegisterAsync(dto);

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.Equal("dispatcher1", result!.Username);
        Assert.Equal(UserRole.Dispatcher, result.Role);
        Assert.Null(result.SetupSecretKey);
        Assert.NotNull(persistedUser);
        Assert.NotEqual("Password123!", persistedUser!.HashedPassword);
    }

    [Fact]
    public async Task RegisterAsync_WhenUsernameExists_ReturnsConflictError()
    {
        var dto = new RegisterUserDto("dispatcher1", "Password123!", UserRole.Dispatcher);
        _repoMock.Setup(r => r.GetUserByUsernameAsync("dispatcher1"))
            .ReturnsAsync(new User { Id = 1, Username = "dispatcher1" });

        var (result, error) = await _sut.RegisterAsync(dto);

        Assert.Null(result);
        Assert.Equal("Username is already taken.", error);
        _repoMock.Verify(r => r.AddUserAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsJwtToken()
    {
        User? registered = null;
        _repoMock.Setup(r => r.GetUserByUsernameAsync("dispatcher1")).ReturnsAsync(() => registered);
        _repoMock.Setup(r => r.AddUserAsync(It.IsAny<User>()))
            .Callback<User>(u => { u.Id = 5; registered = u; })
            .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        await _sut.RegisterAsync(new RegisterUserDto("dispatcher1", "Password123!", UserRole.Dispatcher));

        var (result, error) = await _sut.LoginAsync(new LoginDto("dispatcher1", "Password123!"));

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result!.Token));
        Assert.Equal("dispatcher1", result.User.Username);
    }

    [Fact]
    public async Task LoginAsync_When2faEnabledAndCodeMissing_ReturnsUnauthorizedError()
    {
        User? registered = null;
        _repoMock.Setup(r => r.GetUserByUsernameAsync("admin2fa")).ReturnsAsync(() => registered);
        _repoMock.Setup(r => r.AddUserAsync(It.IsAny<User>()))
            .Callback<User>(u => { u.Id = 2; registered = u; })
            .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var (regResult, _) = await _sut.RegisterAsync(
            new RegisterUserDto("admin2fa", "Password123!", UserRole.Admin, Is2faEnabled: true));

        Assert.NotNull(regResult?.SetupSecretKey);

        var (loginFail, failError) = await _sut.LoginAsync(new LoginDto("admin2fa", "Password123!"));
        Assert.Null(loginFail);
        Assert.Equal("Valid 2FA verification code is required.", failError);

        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(regResult!.SetupSecretKey!));
        var validCode = Convert.ToHexString(hashBytes)[..6];

        var (loginOk, okError) = await _sut.LoginAsync(new LoginDto("admin2fa", "Password123!", validCode));
        Assert.Null(okError);
        Assert.NotNull(loginOk);
    }

    [Fact]
    public async Task CreateAndValidateApiKeyAsync_PersistsSha256HashAndValidatesActiveKey()
    {
        PartnerApiKey? storedKey = null;
        _repoMock.Setup(r => r.GetUserByIdAsync(1)).ReturnsAsync(new User { Id = 1, Username = "dispatcher1" });
        _repoMock.Setup(r => r.AddApiKeyAsync(It.IsAny<PartnerApiKey>()))
            .Callback<PartnerApiKey>(k => { k.Id = 10; storedKey = k; })
            .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var created = await _sut.CreateApiKeyAsync(1, new CreateApiKeyDto("AcmeStore", 30));

        Assert.NotNull(created);
        Assert.StartsWith("fp_live_", created!.RawApiKey);
        Assert.NotNull(storedKey);
        Assert.NotEqual(created.RawApiKey, storedKey!.HashedKey);

        _repoMock.Setup(r => r.GetApiKeyByHashAsync(storedKey.HashedKey)).ReturnsAsync(storedKey);

        var isValid = await _sut.ValidateApiKeyAsync(created.RawApiKey);
        Assert.True(isValid);

        storedKey.IsRevoked = true;
        var isValidAfterRevoke = await _sut.ValidateApiKeyAsync(created.RawApiKey);
        Assert.False(isValidAfterRevoke);
    }
}