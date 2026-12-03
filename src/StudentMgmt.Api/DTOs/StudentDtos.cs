using System.ComponentModel.DataAnnotations;
using StudentMgmt.Api.Validation;

namespace StudentMgmt.Api.DTOs;

/// <summary>
/// Body of POST /api/students and PUT /api/students/{id}.
/// The Data Annotations below are checked automatically by [ApiController];
/// if any rule fails the API answers 400 with the error messages.
/// </summary>
public class StudentRequest
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2-100 characters.")]
    public string Name { get; set; } = string.Empty;

    // DateTime? (nullable) so that [Required] can detect a missing value.
    [Required(ErrorMessage = "Dob is required.")]
    [PastDate]
    public DateTime? Dob { get; set; }

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email is not a valid email address.")]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;
}

/// <summary>
/// What GET /api/students returns for each student (and what POST returns).
/// CreatedByName comes from a JOIN with the Users table.
/// </summary>
public class StudentResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime Dob { get; set; }
    public string Email { get; set; } = string.Empty;
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
