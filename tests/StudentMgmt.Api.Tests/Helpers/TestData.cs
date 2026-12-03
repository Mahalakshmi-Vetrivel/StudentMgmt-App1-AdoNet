using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StudentMgmt.Api.DTOs;

namespace StudentMgmt.Api.Tests.Helpers;

/// <summary>Re-usable fake data so every test does not repeat the same setup lines.</summary>
public static class TestData
{
    public const int TeacherId = 1;

    /// <summary>A valid request body for POST / PUT.</summary>
    public static StudentRequest ValidRequest() => new()
    {
        Name = "Alice Johnson",
        Dob = new DateTime(2005, 1, 15),
        Email = "alice@test.com"
    };

    /// <summary>A student as the repository would return it.</summary>
    public static StudentResponse Student(int id, string name = "Alice Johnson") => new()
    {
        Id = id,
        Name = name,
        Dob = new DateTime(2005, 1, 15),
        Email = $"student{id}@test.com",
        CreatedBy = TeacherId,
        CreatedByName = "Tina Teacher",
        CreatedAt = new DateTime(2026, 12, 1)
    };

    /// <summary>
    /// Gives the controller a fake logged-in user, the same way the JWT middleware would.
    /// (In a unit test there is no HTTP pipeline, so we set ControllerContext ourselves.)
    /// </summary>
    public static void SetUser(ControllerBase controller, int userId, string role)
    {
        var identity = new ClaimsIdentity(
            new[] { new Claim("sub", userId.ToString()), new Claim("role", role) },
            authenticationType: "Test", nameType: "name", roleType: "role");

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }
}
