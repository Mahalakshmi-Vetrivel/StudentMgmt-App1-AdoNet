namespace StudentMgmt.Api.Settings;

/// <summary>
/// Strongly-typed copy of the "Jwt" section in appsettings.json.
/// Program.cs uses it to VALIDATE tokens; JwtTokenGenerator uses it to CREATE tokens.
/// </summary>
public class JwtSettings
{
    public string Key { get; set; } = string.Empty;      // secret used to sign the token
    public string Issuer { get; set; } = string.Empty;   // who created the token (this API)
    public string Audience { get; set; } = string.Empty; // who the token is meant for (our frontend)
    public int ExpiryMinutes { get; set; } = 60;         // token lifetime
}
