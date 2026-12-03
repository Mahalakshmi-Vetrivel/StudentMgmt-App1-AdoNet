// ===== AUTH FILE (removable) - see README "Removing the auth endpoints" =====
namespace StudentMgmt.Api.Models;

/// <summary>
/// One row of the Users table, plus RoleName read from the Roles table (JOIN).
/// Used only inside the API (never returned to the client because it holds PasswordHash).
/// </summary>
public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime Dob { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;   // "Teacher" or "Student"
    public DateTime CreatedAt { get; set; }
}
