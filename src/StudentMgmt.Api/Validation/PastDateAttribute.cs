using System.ComponentModel.DataAnnotations;

namespace StudentMgmt.Api.Validation;

/// <summary>
/// Custom Data Annotation: the date must be in the past (and not before 1900).
/// Usage: [PastDate] public DateTime? Dob { get; set; }
/// </summary>
public class PastDateAttribute : ValidationAttribute
{
    public PastDateAttribute()
        : base("{0} must be a date in the past (after 01-01-1900).") { } // {0} = the property name

    public override bool IsValid(object? value)
    {
        // null is allowed here - [Required] is responsible for "missing value" errors.
        if (value is not DateTime date) return true;
        return date.Date < DateTime.Today && date.Year >= 1900;
    }
}
