using Finlay.PharmaVigilance.Application.Common;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Finlay.PharmaVigilance.Api.Middleware;

public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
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

    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var code = HttpStatusCode.InternalServerError;
        string type = "InternalServerError";
        string message = "An unexpected error occurred.";

        // Mapear tipos de excepción a HTTP Status Codes y tipos
        switch (exception)
        {
            case KeyNotFoundException:
                code = HttpStatusCode.NotFound;
                type = "NotFound";
                message = exception.Message;
                break;

            case ConflictException:
                code = HttpStatusCode.Conflict;
                type = "Conflict";
                message = exception.Message;
                break;

            case ArgumentNullException:
            case ArgumentException:
                code = HttpStatusCode.BadRequest;
                type = "ValidationError";
                message = exception.Message;
                break;

            case InvalidOperationException:
                code = HttpStatusCode.BadRequest;
                type = "OperationError";
                message = exception.Message;
                break;

            case UnauthorizedAccessException:
                // Signed in but not allowed is 403; only a missing or invalid session is 401
                // (the browser reacts to a 401 by renewing or closing the session).
                var signedIn = context.User?.Identity?.IsAuthenticated == true;
                code = signedIn ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized;
                type = signedIn ? "Forbidden" : "Unauthorized";
                message = exception.Message;
                break;

            default:
                // The detail stays in the server log; the client only gets the generic message.
                _logger.LogError(exception, "Unhandled error on {Method} {Path}", context.Request.Method, context.Request.Path);
                break;
        }

        var result = JsonSerializer.Serialize(new
        {
            message,
            type
        });

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)code;
        return context.Response.WriteAsync(result);
    }
}