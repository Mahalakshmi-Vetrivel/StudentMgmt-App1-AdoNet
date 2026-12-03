using StudentMgmt.Api.DTOs;

namespace StudentMgmt.Api.Services;

/// <summary>Business logic for registration and login.</summary>
public interface IAuthService
{
    /// <summary>Registers a user. Returns null if the email is already taken.</summary>
    Task<UserResponse?> RegisterAsync(RegisterRequest request);

    /// <summary>Checks email + password. Returns null if they are wrong.</summary>
    Task<LoginResponse?> LoginAsync(LoginRequest request);
}
