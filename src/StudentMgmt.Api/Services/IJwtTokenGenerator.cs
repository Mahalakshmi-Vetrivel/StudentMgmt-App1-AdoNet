using StudentMgmt.Api.Models;

// ===== AUTH FILE (removable) - see README "Removing the auth endpoints" =====
namespace StudentMgmt.Api.Services;

/// <summary>Creates signed JWT tokens for a logged-in user.</summary>
public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user);
}
