using System.ComponentModel.DataAnnotations;
using StudentMgmt.Api.DTOs;
using StudentMgmt.Api.Tests.Helpers;

namespace StudentMgmt.Api.Tests;

/// <summary>
/// Tests the Data Annotations on StudentRequest. In the real API, [ApiController]
/// runs these rules automatically and returns 400. Here we run them by hand with Validator.
/// </summary>
public class StudentRequestValidationTests
{
    // Runs all [Required], [EmailAddress], [PastDate] ... rules and returns the failures.
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void ValidRequest_HasNoErrors()
    {
        Assert.Empty(Validate(TestData.ValidRequest()));
    }

    [Fact]
    public void EmptyRequest_ReportsNameDobAndEmailAsRequired()
    {
        var errors = Validate(new StudentRequest { Name = "", Email = "", Dob = null });

        var fields = errors.SelectMany(e => e.MemberNames).ToList();
        Assert.Contains("Name", fields);
        Assert.Contains("Dob", fields);
        Assert.Contains("Email", fields);
    }

    [Fact]
    public void InvalidEmail_IsRejected()
    {
        var request = TestData.ValidRequest();
        request.Email = "not-an-email";

        var errors = Validate(request);

        Assert.Contains(errors, e => e.MemberNames.Contains("Email"));
    }

    [Fact]
    public void FutureDob_IsRejected()
    {
        var request = TestData.ValidRequest();
        request.Dob = DateTime.Today.AddDays(1);

        var errors = Validate(request);

        Assert.Contains(errors, e => e.MemberNames.Contains("Dob"));
    }
}
