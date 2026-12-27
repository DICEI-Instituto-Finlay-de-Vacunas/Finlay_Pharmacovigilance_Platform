using Finlay.PharmaVigilance.Application.Common;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Finlay.PharmaVigilance.Api.Middleware;

/// <summary>
/// Turns an exception into an answer. The text is only shown if the platform wrote it; what comes
/// from the database or from a library stays inside.
/// </summary>
public class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The person closed the page or lost the connection: there is nobody to answer.
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            await AnswerAsync(context, exception);
        }
    }

    private Task AnswerAsync(HttpContext context, Exception exception)
    {
        var ours = exception.Source?.StartsWith("Finlay.") == true;
        // Signed in but not allowed is 403; only a missing or invalid session is 401
        // (the browser reacts to a 401 by renewing or closing the session).
        var signedIn = context.User.Identity?.IsAuthenticated == true;

        var (status, type) = exception switch
        {
            BadHttpRequestException bad => (bad.StatusCode, "BadRequest"),
            KeyNotFoundException when ours => (StatusCodes.Status404NotFound, "NotFound"),
            // MySQL "Data too long": a text longer than its place that no other check caught.
            DbUpdateException { InnerException: MySqlException { Number: 1406 } } => (StatusCodes.Status400BadRequest, "ValidationError"),
            // "Cannot delete a parent row": it is used by other data.
            DbUpdateException { InnerException: MySqlException { Number: 1451 } } => (StatusCodes.Status409Conflict, "Conflict"),
            DbUpdateException { InnerException: MySqlException { Number: 1062 } } => (StatusCodes.Status409Conflict, "AlreadyExists"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            ArgumentException when ours => (StatusCodes.Status400BadRequest, "ValidationError"),
            InvalidOperationException when ours => (StatusCodes.Status400BadRequest, "OperationError"),
            UnauthorizedAccessException when ours => signedIn
                ? (StatusCodes.Status403Forbidden, "Forbidden") : (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _ => (StatusCodes.Status500InternalServerError, "InternalServerError")
        };

        var message = exception switch
        {
            BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } => "Lo que envía es demasiado grande.",
            BadHttpRequestException => "El servidor no entendió la petición.",
            DbUpdateException when type == "AlreadyExists" => "Ese dato ya existe.",
            DbUpdateException when status == 409 => "Hay otros datos que lo usan y no se puede borrar.",
            DbUpdateException when status == 400 => "Hay un texto demasiado largo.",
            _ when status < 500 => exception.Message,
            _ => "Algo falló en el servidor. Vuelva a intentarlo en unos minutos."
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled error on {Method} {Route}", context.Request.Method,
                (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText);

        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new { message, type });
    }
}
