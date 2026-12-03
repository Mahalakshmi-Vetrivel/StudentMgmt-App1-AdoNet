using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentMgmt.Api.DTOs;
using StudentMgmt.Api.Repositories;

namespace StudentMgmt.Api.Controllers;

/// <summary>
/// The FOUR student endpoints (and nothing else):
///   GET    /api/students        Student + Teacher  -> 200
///   POST   /api/students        Teacher only       -> 201
///   PUT    /api/students/{id}   Teacher only       -> 204 / 404
///   DELETE /api/students/{id}   Teacher only       -> 204 / 404
/// </summary>
[ApiController]              // automatic 400 for invalid DTOs + [FromBody] binding
[Route("api/students")]
[Authorize]                  // every action needs a valid JWT, otherwise 401
public class StudentsController : ControllerBase
{
    private const string TeacherRole = "Teacher";
    private readonly IStudentRepository _repository;

    // The repository is INJECTED (Dependency Injection). In tests we pass a Moq fake instead.
    public StudentsController(IStudentRepository repository)
    {
        _repository = repository;
    }

    // GET /api/students  - any logged-in user (Student or Teacher)
    [HttpGet]
    [ProducesResponseType(typeof(List<StudentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<StudentResponse>>> GetAll()
    {
        var students = await _repository.GetAllAsync();
        return Ok(students);
    }

    // POST /api/students  - Teacher only (a Student gets 403 Forbidden)
    [HttpPost]
    [Authorize(Roles = TeacherRole)]
    [ProducesResponseType(typeof(StudentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StudentResponse>> Create([FromBody] StudentRequest? request)
    {
        if (request is null)
            return BadRequest(new ErrorResponse(400, "Request body is required."));

        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(new ErrorResponse(401, "The token does not contain a valid user id."));

        var created = await _repository.CreateAsync(request, userId.Value);

        // 201 Created + the new student. (We do not use CreatedAtAction because the
        // assignment does not allow a GET /api/students/{id} endpoint to point to.)
        return StatusCode(StatusCodes.Status201Created, created);
    }

    // PUT /api/students/5  - Teacher only
    [HttpPut("{id:int}")]
    [Authorize(Roles = TeacherRole)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] StudentRequest? request)
    {
        if (id <= 0)
            return BadRequest(new ErrorResponse(400, "Id must be a positive number."));
        if (request is null)
            return BadRequest(new ErrorResponse(400, "Request body is required."));

        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(new ErrorResponse(401, "The token does not contain a valid user id."));

        var updated = await _repository.UpdateAsync(id, request, userId.Value);
        if (!updated)
            return NotFound(new ErrorResponse(404, $"Student with id {id} was not found."));

        return NoContent(); // 204 = success, no body
    }

    // DELETE /api/students/5  - Teacher only
    [HttpDelete("{id:int}")]
    [Authorize(Roles = TeacherRole)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0)
            return BadRequest(new ErrorResponse(400, "Id must be a positive number."));

        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(new ErrorResponse(401, "The token does not contain a valid user id."));

        var deleted = await _repository.DeleteAsync(id, userId.Value);
        if (!deleted)
            return NotFound(new ErrorResponse(404, $"Student with id {id} was not found."));

        return NoContent();
    }

    /// <summary>
    /// Reads the logged-in user's id from the "sub" claim of the JWT.
    /// "User" is the ClaimsPrincipal that the JWT middleware built from the token.
    /// </summary>
    private int? GetCurrentUserId()
    {
        var sub = User.FindFirst("sub")?.Value;
        return int.TryParse(sub, out var id) ? id : null;
    }
}
