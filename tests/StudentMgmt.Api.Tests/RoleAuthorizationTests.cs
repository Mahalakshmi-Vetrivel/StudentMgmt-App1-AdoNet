using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using StudentMgmt.Api.Controllers;
using StudentMgmt.Api.DTOs;
using StudentMgmt.Api.Models;
using StudentMgmt.Api.Repositories;
using StudentMgmt.Api.Services;
using StudentMgmt.Api.Settings;
using StudentMgmt.Api.Tests.Helpers;

namespace StudentMgmt.Api.Tests;

/// <summary>
/// ROLE RULES: Students may only read, Teachers may do full CRUD.
/// Part 1 checks the [Authorize] attributes on the controller (fast, pure unit test).
/// Part 2 sends real HTTP requests through the real pipeline (JWT + roles + middleware)
/// using an in-memory test server. The repository is still a Moq fake, so no database is used.
/// </summary>
public class RoleAuthorizationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly Mock<IStudentRepository> _repository = new();

    public RoleAuthorizationTests(WebApplicationFactory<Program> factory)
    {
        // Replace the real ADO.NET repository with the Moq fake inside the test server.
        _factory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddScoped(_ => _repository.Object)));
    }

    // ================================================== Part 1: attributes

    // Finds the [Authorize] attribute on a StudentsController method.
    private static AuthorizeAttribute? AuthorizeOn(string methodName) =>
        typeof(StudentsController).GetMethod(methodName)!.GetCustomAttribute<AuthorizeAttribute>();

    [Fact]
    public void Controller_RequiresLogin_ForEveryAction()
    {
        Assert.NotNull(typeof(StudentsController).GetCustomAttribute<AuthorizeAttribute>());
    }

    [Theory]
    [InlineData(nameof(StudentsController.Create))]
    [InlineData(nameof(StudentsController.Update))]
    [InlineData(nameof(StudentsController.Delete))]
    public void WriteActions_AreRestrictedToTeacher(string methodName)
    {
        Assert.Equal("Teacher", AuthorizeOn(methodName)?.Roles);
    }

    [Fact]
    public void GetAll_HasNoRoleRestriction_SoStudentsCanRead()
    {
        Assert.Null(AuthorizeOn(nameof(StudentsController.GetAll)));
    }

    // ================================================== Part 2: real HTTP requests

    // Creates an HttpClient that sends a JWT for the given role.
    private HttpClient ClientFor(string? role)
    {
        var client = _factory.CreateClient();
        if (role is null) return client; // no token at all

        // Use the API's own token generator + settings so the token is valid.
        var settings = _factory.Services.GetRequiredService<IOptions<JwtSettings>>();
        var generator = new JwtTokenGenerator(settings);
        var (token, _) = generator.GenerateToken(new User { Id = 1, Name = "Test", Email = "t@test.com", RoleName = role });

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task NoToken_GetStudents_Returns401()
    {
        var response = await ClientFor(null).GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Student_GetStudents_Returns200()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<StudentResponse> { TestData.Student(1) });

        var response = await ClientFor("Student").GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Student_Post_Returns403_AndRepositoryIsNeverCalled()
    {
        var response = await ClientFor("Student").PostAsJsonAsync("/api/students", TestData.ValidRequest());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        _repository.Verify(r => r.CreateAsync(It.IsAny<StudentRequest>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Student_PutAndDelete_Return403()
    {
        var client = ClientFor("Student");

        var put = await client.PutAsJsonAsync("/api/students/1", TestData.ValidRequest());
        var delete = await client.DeleteAsync("/api/students/1");

        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Teacher_Post_Returns201()
    {
        _repository.Setup(r => r.CreateAsync(It.IsAny<StudentRequest>(), 1)).ReturnsAsync(TestData.Student(10));

        var response = await ClientFor("Teacher").PostAsJsonAsync("/api/students", TestData.ValidRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Teacher_PostInvalidBody_Returns400_WithFieldErrors()
    {
        var response = await ClientFor("Teacher").PostAsJsonAsync("/api/students", new { name = "", email = "bad" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error!.Errors);
        Assert.True(error.Errors!.ContainsKey("Email"));
    }

    [Fact]
    public async Task RepositoryThrows_ClientGets500Json()
    {
        _repository.Setup(r => r.GetAllAsync()).ThrowsAsync(new InvalidOperationException("DB down"));

        var response = await ClientFor("Teacher").GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal(500, error!.Status);
    }
}
