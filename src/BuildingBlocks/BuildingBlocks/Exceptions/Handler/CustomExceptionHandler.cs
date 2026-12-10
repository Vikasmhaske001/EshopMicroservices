using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Exceptions.Handler;

/// <summary>
/// Catches any exception thrown while handling a request and turns it into a
/// ProblemDetails JSON response with the matching HTTP status code.
/// </summary>
public class CustomExceptionHandler : IExceptionHandler
{
    private readonly ILogger<CustomExceptionHandler> _logger;

    public CustomExceptionHandler(ILogger<CustomExceptionHandler> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Logs the exception, writes the error response, and returns true to tell
    /// ASP.NET Core the exception has been handled.
    /// </summary>
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        _logger.LogError(
            "Error Message: {exceptionMessage}, Time of occurrence {time}",
            exception.Message,
            DateTime.UtcNow);

        int statusCode = GetStatusCode(exception);
        context.Response.StatusCode = statusCode;

        ProblemDetails problemDetails = new ProblemDetails();
        problemDetails.Title = exception.GetType().Name;
        problemDetails.Detail = exception.Message;
        problemDetails.Status = statusCode;
        problemDetails.Instance = context.Request.Path;
        problemDetails.Extensions.Add("traceId", context.TraceIdentifier);

        if (exception is ValidationException validationException)
        {
            problemDetails.Extensions.Add("ValidationErrors", validationException.Errors);
        }

        await context.Response.WriteAsJsonAsync(problemDetails, cancellationToken: cancellationToken);

        return true;
    }

    /// <summary>
    /// Chooses the HTTP status code for an exception type.
    /// Anything not listed here is treated as a server error (500).
    /// </summary>
    private static int GetStatusCode(Exception exception)
    {
        if (exception is ValidationException)
        {
            return StatusCodes.Status400BadRequest;
        }

        if (exception is BadRequestException)
        {
            return StatusCodes.Status400BadRequest;
        }

        if (exception is ForbiddenAccessException)
        {
            return StatusCodes.Status403Forbidden;
        }

        if (exception is NotFoundException)
        {
            return StatusCodes.Status404NotFound;
        }

        return StatusCodes.Status500InternalServerError;
    }
}
