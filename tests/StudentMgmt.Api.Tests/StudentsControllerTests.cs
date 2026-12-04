using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentMgmt.Api.Controllers;
using StudentMgmt.Api.DTOs;
using StudentMgmt.Api.Repositories;
using StudentMgmt.Api.Tests.Helpers;

namespace StudentMgmt.Api.Tests;

/// <summary>
/// Unit tests for StudentsController. The repository is a Moq FAKE, so no database is used.
/// Every test follows Arrange (prepare) - Act (call the method) - Assert (check the result).
/// </summary>
public class StudentsControllerTests
{
    private readonly Mock<IStudentRepository> _repository = new();
    private readonly StudentsController _controller;

    public StudentsControllerTests()
    {
        // xUnit creates a NEW instance of this class for every test, so each test gets a fresh mock.
        _controller = new StudentsController(_repository.Object);
        TestData.SetUser(_controller, TestData.TeacherId, "Teacher");
    }

    // ------------------------------------------------------------ GET
    [Fact]
    public async Task GetAll_ReturnsOk_WithAllStudents()
    {
        // Arrange
        var students = new List<StudentResponse> { TestData.Student(1), TestData.Student(2, "Bob") };
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync(students);

        // Act
        var result = await _controller.GetAll();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var body = Assert.IsAssignableFrom<List<StudentResponse>>(ok.Value);
        Assert.Equal(2, body.Count);
        Assert.Equal("Tina Teacher", body[0].CreatedByName);
    }

    [Fact]
    public async Task GetAll_ReturnsOk_WithEmptyList_WhenNoStudents()
    {
        // Arrange
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<StudentResponse>());

        // Act
        var result = await _controller.GetAll();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Empty(Assert.IsAssignableFrom<List<StudentResponse>>(ok.Value));
    }

    // ------------------------------------------------------------ POST
    [Fact]
    public async Task Create_ValidRequest_Returns201_AndPassesLoggedInUserId()
    {
        // Arrange
        var request = TestData.ValidRequest();
        _repository.Setup(r => r.CreateAsync(request, TestData.TeacherId)).ReturnsAsync(TestData.Student(10));

        // Act
        var result = await _controller.Create(request);

        // Assert
        var created = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal(10, Assert.IsType<StudentResponse>(created.Value).Id);
        // The id from the JWT "sub" claim must be used as CreatedBy / PerformedBy.
        _repository.Verify(r => r.CreateAsync(request, TestData.TeacherId), Times.Once);
    }

    [Fact]
    public async Task Create_NullBody_Returns400_AndDoesNotCallRepository()
    {
        // Act
        var result = await _controller.Create(null);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, Assert.IsType<ErrorResponse>(badRequest.Value).Status);
        _repository.Verify(r => r.CreateAsync(It.IsAny<StudentRequest>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Create_TokenWithoutUserId_Returns401()
    {
        // Arrange: a logged-in user whose "sub" claim is missing / not a number
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[] { new Claim("sub", "abc") }, "Test"));

        // Act
        var result = await _controller.Create(TestData.ValidRequest());

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    // ------------------------------------------------------------ PUT
    [Fact]
    public async Task Update_ExistingStudent_Returns204()
    {
        // Arrange
        var request = TestData.ValidRequest();
        _repository.Setup(r => r.UpdateAsync(5, request, TestData.TeacherId)).ReturnsAsync(true);

        // Act
        var result = await _controller.Update(5, request);

        // Assert
        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Update_UnknownId_Returns404()
    {
        // Arrange: the repository says "no row was updated"
        _repository.Setup(r => r.UpdateAsync(999, It.IsAny<StudentRequest>(), It.IsAny<int>())).ReturnsAsync(false);

        // Act
        var result = await _controller.Update(999, TestData.ValidRequest());

        // Assert
        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Contains("999", Assert.IsType<ErrorResponse>(notFound.Value).Message);
    }

    [Theory]               // [Theory] = the same test runs once per [InlineData] value
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Update_InvalidId_Returns400(int invalidId)
    {
        // Act
        var result = await _controller.Update(invalidId, TestData.ValidRequest());

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        _repository.Verify(r => r.UpdateAsync(It.IsAny<int>(), It.IsAny<StudentRequest>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Update_NullBody_Returns400()
    {
        // Act
        var result = await _controller.Update(5, null);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
    }

    // ------------------------------------------------------------ DELETE
    [Fact]
    public async Task Delete_ExistingStudent_Returns204()
    {
        // Arrange
        _repository.Setup(r => r.DeleteAsync(5, TestData.TeacherId)).ReturnsAsync(true);

        // Act
        var result = await _controller.Delete(5);

        // Assert
        Assert.IsType<NoContentResult>(result);
        _repository.Verify(r => r.DeleteAsync(5, TestData.TeacherId), Times.Once);
    }

    [Fact]
    public async Task Delete_UnknownId_Returns404()
    {
        // Arrange
        _repository.Setup(r => r.DeleteAsync(999, It.IsAny<int>())).ReturnsAsync(false);

        // Act
        var result = await _controller.Delete(999);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result);
    }

    // ------------------------------------------------------------ exceptions
    [Fact]
    public async Task GetAll_RepositoryThrows_ExceptionIsPassedToGlobalHandler()
    {
        // Arrange: simulate a database failure (e.g. SQL Server is down)
        _repository.Setup(r => r.GetAllAsync()).ThrowsAsync(new InvalidOperationException("Database unavailable"));

        // Act + Assert: the controller does not swallow the error; the global middleware
        // (see ExceptionHandlingMiddlewareTests) turns it into a 500 JSON response.
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _controller.GetAll());
        Assert.Equal("Database unavailable", ex.Message);
    }

    [Fact]
    public async Task Create_RepositoryThrows_ExceptionIsPassedToGlobalHandler()
    {
        // Arrange
        _repository.Setup(r => r.CreateAsync(It.IsAny<StudentRequest>(), It.IsAny<int>()))
                   .ThrowsAsync(new TimeoutException("SQL timeout"));

        // Act + Assert
        await Assert.ThrowsAsync<TimeoutException>(() => _controller.Create(TestData.ValidRequest()));
    }
}
