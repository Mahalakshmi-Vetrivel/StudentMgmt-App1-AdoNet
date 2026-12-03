using System.ComponentModel.DataAnnotations;
using StudentMgmt.Api.Validation;

// ===== AUTH FILE (removable) - see README "Removing the auth endpoints" =====
namespace StudentMgmt.Api.DTOs;

/// <summary>Body of POST /api/auth/register.</summary>
public class RegisterRequest
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2-100 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Dob is required.")]
    [PastDate]
    public DateTime? Dob { get; set; }

    // Only these two words are accepted (they match the RoleName rows in the Roles table).
    [Required(ErrorMessage = "Designation is required.")]
    [RegularExpression("^(Teacher|Student)$", ErrorMessage = "Designation must be 'Teacher' or 'Student'.")]
    public string Designation { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email is not a valid email address.")]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Body of POST /api/auth/login.</summary>
public class LoginRequest
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email is not a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Returned by register (201). Never contains the password or hash.</summary>
public record UserResponse(int Id, string Name, string Email, string Role);

/// <summary>Returned by login (200). The frontend stores Token in localStorage.</summary>
public record LoginResponse(string Token, DateTime ExpiresAt, int UserId, string Name, string Email, string Role);
