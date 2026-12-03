using System.Text.Json;
using StudentMgmt.Api.DTOs;

namespace StudentMgmt.Api.Middleware;

/// <summary>
/// Small helper that writes an <see cref="ErrorResponse"/> as JSON to the HTTP response.
/// Used by the exception middleware and by the JWT 401/403 handlers in Program.cs,
/// so every error looks the same to the frontend.
/// </summary>
public static class ErrorResponseWriter
{
    // camelCase property names ("status", "message") - same as normal controller output.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task WriteAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        var body = new ErrorResponse(statusCode, message);
        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}
