using Booking.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Booking.API.Handlers;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            BookingOverlapException => (StatusCodes.Status409Conflict, "Time slot not available"),
            InvalidStatusTransitionException => (StatusCodes.Status409Conflict, "Invalid status change"),
            ProviderUnavailableException => (StatusCodes.Status409Conflict, "Provider unavailable"),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "The appointment was changed by someone else"),
            DomainException => (StatusCodes.Status400BadRequest, "Invalid request"),
            _ => (0, string.Empty)
        };

        // Unknown errors: log them WITH the exception, and let ASP.NET return a standard 500
        if (status == 0)
        {
            logger.LogError(exception, "Unhandled exception on {Method} {Path}",
                context.Request.Method, context.Request.Path);
            return false;
        }

        // Expected business errors: a warning with the details, no stack trace
        logger.LogWarning("Request rejected: {ExceptionType} - {Message} ({StatusCode})",
            exception.GetType().Name, exception.Message, status);

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = exception is DbUpdateConcurrencyException
                ? "Reload the appointment and try again."
                : exception.Message
        }, ct);

        return true;
    }
}