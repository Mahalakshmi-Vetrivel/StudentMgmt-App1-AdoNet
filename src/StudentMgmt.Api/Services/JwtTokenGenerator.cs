using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StudentMgmt.Api.Models;
using StudentMgmt.Api.Settings;

// ===== AUTH FILE (removable) - see README "Removing the auth endpoints" =====
namespace StudentMgmt.Api.Services;

/// <summary>
/// Builds the JWT returned by /api/auth/login.
/// A JWT has 3 parts: header.payload.signature (Base64). The payload holds "claims"
/// (facts about the user). The signature proves the token was made by THIS server
/// with the secret key, so nobody can change the role inside it.
/// </summary>
public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtSettings _settings;

    // IOptions<JwtSettings> = the "Jwt" section of appsettings.json (registered in Program.cs).
    public JwtTokenGenerator(IOptions<JwtSettings> options)
    {
        _settings = options.Value;
    }

    public (string Token, DateTime ExpiresAt) GenerateToken(User user)
    {
        // Short claim names. Program.cs sets NameClaimType = "name" and RoleClaimType = "role",
        // which is how [Authorize(Roles = "Teacher")] finds the role.
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),          // "sub"   = user id
            new(JwtRegisteredClaimNames.Email, user.Email),                // "email"
            new("name", user.Name),                                        // "name"
            new("role", user.RoleName),                                    // "role"  = Teacher / Student
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())    // unique token id
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(_settings.ExpiryMinutes);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        // Serialize to the compact "xxxxx.yyyyy.zzzzz" string.
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
