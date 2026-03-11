using FluentValidation;
using System.Text.Json;

namespace AttendanceService.Middleware;

// ─────────────────────────────────────────
// GLOBAL EXCEPTION HANDLER MIDDLEWARE
//
// WHY this pattern?
// Without it:
//   → ValidationException → 500 Internal Server Error (HTML page)
//   → UnauthorizedAccessException → 500 (not 401!)
//   → InvalidOperationException → 500 with stack trace exposed
//
// With it:
//   → ValidationException → 400 Bad Request + field errors JSON
//   → UnauthorizedAccessException → 401 Unauthorized
//   → InvalidOperationException → 409 Conflict (business rule)
//   → Everything else → 500 (no stack trace leaked to client)
//
// This is the SINGLE place where all errors are handled.
// Handlers and services throw — this catches and formats.
// ─────────────────────────────────────────
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        object response;

        switch (exception)
        {
            // ─────────────────────────────────────────
            // Validation failed (FluentValidation + MediatR pipeline)
            // Returns 400 with list of field errors — client knows exactly what to fix
            // ─────────────────────────────────────────
            case ValidationException validationEx:
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                response = new
                {
                    Status  = 400,
                    Error   = "Validation Failed",
                    Errors  = validationEx.Errors.Select(e => new
                    {
                        Field   = e.PropertyName,
                        Message = e.ErrorMessage
                    })
                };
                _logger.LogWarning("Validation failed: {Errors}", validationEx.Message);
                break;

            // ─────────────────────────────────────────
            // Business rule violation — e.g. "Employee already checked in"
            // 409 Conflict = the request is valid but conflicts with current state
            // ─────────────────────────────────────────
            case InvalidOperationException businessEx:
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                response = new { Status = 409, Error = businessEx.Message };
                _logger.LogWarning("Business rule violation: {Message}", businessEx.Message);
                break;

            // ─────────────────────────────────────────
            // Auth failed — LoginHandler throws this on bad credentials
            // 401 Unauthorized
            // ─────────────────────────────────────────
            case UnauthorizedAccessException:
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                response = new { Status = 401, Error = "Unauthorized" };
                _logger.LogWarning("Unauthorized access attempt.");
                break;

            // ─────────────────────────────────────────
            // Everything else → 500, but we NEVER leak stack trace to client
            // Log the full exception server-side for debugging
            // ─────────────────────────────────────────
            default:
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                response = new { Status = 500, Error = "An unexpected error occurred." };
                _logger.LogError(exception, "Unhandled exception.");
                break;
        }

        var json = JsonSerializer.Serialize(response);
        await context.Response.WriteAsync(json);
    }
}
