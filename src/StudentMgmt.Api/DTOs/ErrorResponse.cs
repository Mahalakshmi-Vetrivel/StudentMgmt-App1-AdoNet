namespace StudentMgmt.Api.DTOs;

/// <summary>
/// The ONE error shape the API always returns (400, 401, 403, 404, 409, 500).
/// Example JSON: { "status": 404, "message": "Student with id 99 was not found.", "errors": null }
/// "errors" is only filled for validation failures: { "Email": ["The Email field is not a valid e-mail address."] }
/// </summary>
public record ErrorResponse(int Status, string Message, IDictionary<string, string[]>? Errors = null);
