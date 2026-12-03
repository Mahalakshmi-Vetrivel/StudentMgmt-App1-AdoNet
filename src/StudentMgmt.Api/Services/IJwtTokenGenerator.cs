using StudentMgmt.Api.Models;

namespace StudentMgmt.Api.Services;

/// <summary>Creates signed JWT tokens for a logged-in user.</summary>
public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user);
}
