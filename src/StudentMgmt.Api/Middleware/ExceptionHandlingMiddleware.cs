using Microsoft.Data.SqlClient;

namespace StudentMgmt.Api.Middleware;

/// <summary>
/// GLOBAL exception handler. It wraps every request in try/catch, so if ANY code
/// (controller, repository, ...) throws, the client still gets a clean JSON error
/// instead of a crash page / stack trace.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;                              // the rest of the pipeline
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // ASP.NET Core calls this once per HTTP request.
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context); // run the controller etc.
        }
        catch (Exception ex)
        {
            // Full details go to the log (for developers), NOT to the client (security).
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);

            // If part of the response was already sent we cannot change the status code any more.
            if (context.Response.HasStarted) throw;

            var (statusCode, message) = MapException(ex);
            await ErrorResponseWriter.WriteAsync(context, statusCode, message);
        }
    }

    /// <summary>Decides which HTTP status + safe message belongs to an exception type.</summary>
    public static (int StatusCode, string Message) MapException(Exception ex) => ex switch
    {
        // SQL Server error 2627 / 2601 = UNIQUE constraint violated (e.g. duplicate e-mail).
        SqlException sql when sql.Number is 2627 or 2601
            => (StatusCodes.Status409Conflict, "A record with the same unique value (for example the email) already exists."),

        // Any other database problem (server down, timeout, wrong procedure name, ...).
        SqlException
            => (StatusCodes.Status500InternalServerError, "A database error occurred. Please try again later."),

        // Bad argument passed by the caller.
        ArgumentException
            => (StatusCodes.Status400BadRequest, ex.Message),

        // Everything else.
        _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred. Please try again later.")
    };
}
