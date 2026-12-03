using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentMgmt.Api.DTOs;
using StudentMgmt.Api.Services;

// ===== AUTH FILE (removable) - see README "Removing the auth endpoints" =====
namespace StudentMgmt.Api.Controllers;

/// <summary>
///   POST /api/auth/register  -> 201 (or 409 if the email exists)
///   POST /api/auth/login     -> 200 + JWT (or 401 for wrong email/password)
/// </summary>
[ApiController]
[Route("api/auth")]
[AllowAnonymous] // you obviously cannot have a token before logging in
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register([FromBody] RegisterRequest request)
    {
        var user = await _authService.RegisterAsync(request);
        if (user is null)
            return Conflict(new ErrorResponse(409, "An account with this email already exists."));

        return StatusCode(StatusCodes.Status201Created, user);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        if (result is null)
            return Unauthorized(new ErrorResponse(401, "Invalid email or password."));

        return Ok(result);
    }
}
