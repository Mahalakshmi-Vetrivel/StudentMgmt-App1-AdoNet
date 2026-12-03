using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using StudentMgmt.Api.Settings;

namespace StudentMgmt.Api.Tests.Helpers;

/// <summary>
/// Creates a REAL signed JWT for the HTTP role tests, using the same key/issuer/audience
/// as the API (read from appsettings.json). It is independent of the auth endpoints,
/// so these tests keep working even if AuthController/AuthService are removed.
/// </summary>
public static class TestTokenFactory
{
    public static string Create(JwtSettings settings, int userId, string role)
    {
        var claims = new[]
        {
            new Claim("sub", userId.ToString()),
            new Claim("name", $"Test {role}"),
            new Claim("role", role)
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
