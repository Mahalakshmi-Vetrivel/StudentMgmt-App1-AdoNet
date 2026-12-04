using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using StudentMgmt.Api.Middleware;

namespace StudentMgmt.Api.Tests;

/// <summary>Checks that ANY unhandled exception becomes a clean JSON error response.</summary>
public class ExceptionHandlingMiddlewareTests
{
    // Runs the middleware with a "next" step that throws the given exception,
    // and returns the status code + parsed JSON body that the client would receive.
    private static async Task<(int Status, JsonElement Body)> RunWithException(Exception toThrow)
    {
        var middleware = new ExceptionHandlingMiddleware(
            next: _ => throw toThrow,                                   // fake "rest of the pipeline"
            logger: NullLogger<ExceptionHandlingMiddleware>.Instance);  // logger that does nothing

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();                     // capture what is written

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var json = await JsonDocument.ParseAsync(context.Response.Body);
        return (context.Response.StatusCode, json.RootElement);
    }

    [Fact]
    public async Task UnexpectedException_Returns500_WithSafeMessage()
    {
        // Act
        var (status, body) = await RunWithException(new InvalidOperationException("secret internal details"));

        // Assert
        Assert.Equal(500, status);
        Assert.Equal(500, body.GetProperty("status").GetInt32());
        // The internal message must NOT leak to the client.
        Assert.DoesNotContain("secret", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ArgumentException_Returns400()
    {
        // Act
        var (status, body) = await RunWithException(new ArgumentException("Bad value"));

        // Assert
        Assert.Equal(400, status);
        Assert.Equal("Bad value", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task NoException_ResponseIsUntouched()
    {
        // Arrange
        var middleware = new ExceptionHandlingMiddleware(
            next: ctx => { ctx.Response.StatusCode = 204; return Task.CompletedTask; },
            logger: NullLogger<ExceptionHandlingMiddleware>.Instance);
        var context = new DefaultHttpContext();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        Assert.Equal(204, context.Response.StatusCode);
    }
}
