using Moq;
using StudentMgmt.Api.DTOs;
using StudentMgmt.Api.Models;
using StudentMgmt.Api.Repositories;
using StudentMgmt.Api.Services;

namespace StudentMgmt.Api.Tests;

/// <summary>Unit tests for registration and login logic (user repository is mocked).</summary>
public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IJwtTokenGenerator> _tokens = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _service = new AuthService(_users.Object, _tokens.Object);
    }

    private static RegisterRequest NewTeacher() => new()
    {
        Name = "Tina Teacher",
        Dob = new DateTime(1985, 4, 10),
        Designation = "Teacher",
        Email = "  Tina@School.com ",
        Password = "Pass@123"
    };

    [Fact]
    public async Task Register_NewEmail_SavesBCryptHash_NotPlainPassword()
    {
        // Arrange: capture the User object that the service passes to the repository
        User? saved = null;
        _users.Setup(u => u.EmailExistsAsync("tina@school.com")).ReturnsAsync(false);
        _users.Setup(u => u.CreateAsync(It.IsAny<User>()))
              .Callback<User>(u => saved = u)
              .ReturnsAsync(7);

        // Act
        var result = await _service.RegisterAsync(NewTeacher());

        // Assert
        Assert.NotNull(result);
        Assert.Equal(7, result!.Id);
        Assert.Equal("Teacher", result.Role);
        Assert.Equal("tina@school.com", saved!.Email);                       // trimmed + lower-cased
        Assert.NotEqual("Pass@123", saved.PasswordHash);                     // never plain text
        Assert.True(BCrypt.Net.BCrypt.Verify("Pass@123", saved.PasswordHash)); // but it is a valid hash
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsNull_AndDoesNotInsert()
    {
        // Arrange
        _users.Setup(u => u.EmailExistsAsync(It.IsAny<string>())).ReturnsAsync(true);

        // Act
        var result = await _service.RegisterAsync(NewTeacher());

        // Assert
        Assert.Null(result);
        _users.Verify(u => u.CreateAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_CorrectPassword_ReturnsToken()
    {
        // Arrange
        var user = new User { Id = 3, Name = "Sam", Email = "sam@test.com", RoleName = "Student",
                              PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass@123") };
        _users.Setup(u => u.GetByEmailAsync("sam@test.com")).ReturnsAsync(user);
        _tokens.Setup(t => t.GenerateToken(user)).Returns(("fake.jwt.token", DateTime.UtcNow.AddHours(1)));

        // Act
        var result = await _service.LoginAsync(new LoginRequest { Email = "sam@test.com", Password = "Pass@123" });

        // Assert
        Assert.NotNull(result);
        Assert.Equal("fake.jwt.token", result!.Token);
        Assert.Equal("Student", result.Role);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsNull()
    {
        // Arrange
        var user = new User { Id = 3, Email = "sam@test.com", RoleName = "Student",
                              PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass@123") };
        _users.Setup(u => u.GetByEmailAsync("sam@test.com")).ReturnsAsync(user);

        // Act
        var result = await _service.LoginAsync(new LoginRequest { Email = "sam@test.com", Password = "WRONG" });

        // Assert
        Assert.Null(result);
        _tokens.Verify(t => t.GenerateToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsNull()
    {
        // Arrange
        _users.Setup(u => u.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);

        // Act
        var result = await _service.LoginAsync(new LoginRequest { Email = "nobody@test.com", Password = "x" });

        // Assert
        Assert.Null(result);
    }
}
