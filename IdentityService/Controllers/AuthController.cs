using System.Security.Claims;
using IdentityService.DTOs;
using IdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers;


[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponseDto>> Register([FromBody] RegisterUserDto dto)
    {
        var (result, error) = await _authService.RegisterAsync(dto);
        if (error != null)
            return Conflict(new ProblemDetails { Title = "Registration failed", Detail = error });

        return CreatedAtAction(nameof(GetUserById), new { id = result!.Id }, result);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthTokenResponseDto>> Login([FromBody] LoginDto dto)
    {
        var (result, error) = await _authService.LoginAsync(dto);
        if (error != null)
            return Unauthorized(new ProblemDetails { Title = "Authentication failed", Detail = error });

        return Ok(result);
    }

    [Authorize]
    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<UserResponseDto>>> GetAllUsers()
    {
        var users = await _authService.GetAllUsersAsync();
        return Ok(users);
    }

    [Authorize]
    [HttpGet("users/{id:int}")]
    public async Task<ActionResult<UserResponseDto>> GetUserById(int id)
    {
        var user = await _authService.GetUserByIdAsync(id);
        return user is null ? NotFound() : Ok(user);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("users/{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
    {
        var updated = await _authService.UpdateUserAsync(id, dto);
        return updated ? NoContent() : NotFound();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("users/{id:int}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var deleted = await _authService.DeleteUserAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    [Authorize]
    [HttpPost("apikeys")]
    public async Task<ActionResult<ApiKeyCreatedResponseDto>> CreateApiKey([FromBody] CreateApiKeyDto dto)
    {
        var userId = GetAuthenticatedUserId();
        if (userId is null) return Unauthorized();

        var created = await _authService.CreateApiKeyAsync(userId.Value, dto);
        return created is null ? NotFound() : CreatedAtAction(nameof(GetMyApiKeys), null, created);
    }

    [Authorize]
    [HttpGet("apikeys")]
    public async Task<ActionResult<IEnumerable<ApiKeyResponseDto>>> GetMyApiKeys()
    {
        var userId = GetAuthenticatedUserId();
        if (userId is null) return Unauthorized();

        var keys = await _authService.GetUserApiKeysAsync(userId.Value);
        return Ok(keys);
    }

    [Authorize]
    [HttpPut("apikeys/{id:int}")]
    public async Task<IActionResult> UpdateApiKey(int id, [FromBody] UpdateApiKeyDto dto)
    {
        var userId = GetAuthenticatedUserId();
        if (userId is null) return Unauthorized();

        var updated = await _authService.UpdateApiKeyAsync(id, userId.Value, dto);
        return updated ? NoContent() : NotFound();
    }

    [Authorize]
    [HttpDelete("apikeys/{id:int}")]
    public async Task<IActionResult> DeleteApiKey(int id)
    {
        var userId = GetAuthenticatedUserId();
        if (userId is null) return Unauthorized();

        var deleted = await _authService.DeleteApiKeyAsync(id, userId.Value);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("apikeys/validate")]
    public async Task<IActionResult> ValidateApiKey([FromHeader(Name = "X-Api-Key")] string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            return Unauthorized();

        var isValid = await _authService.ValidateApiKeyAsync(apiKey);
        return isValid ? Ok(new { valid = true }) : Unauthorized();
    }

    private int? GetAuthenticatedUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id) ? id : null;
    }
}