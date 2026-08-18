using LegalAI.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LegalAI.API.Infrastructure;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problemDetails = MapException(exception);

        if (problemDetails.Status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "An unhandled exception occurred while processing the request.");
        }

        httpContext.Response.StatusCode = problemDetails.Status
            ?? StatusCodes.Status500InternalServerError;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
    }

    private static ProblemDetails MapException(Exception exception)
    {
        return exception switch
        {
            RequestValidationException validationException => CreateValidationProblem(validationException),
            AuthenticationFailedException => CreateProblem(
                StatusCodes.Status401Unauthorized,
                "Authentication Failed",
                exception.Message,
                "https://tools.ietf.org/html/rfc9110#section-15.5.2"),
            BadRequestException => CreateProblem(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                exception.Message,
                "https://tools.ietf.org/html/rfc9110#section-15.5.1"),
            NotFoundException => CreateProblem(
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                exception.Message,
                "https://tools.ietf.org/html/rfc9110#section-15.5.5"),
            ConflictException => CreateProblem(
                StatusCodes.Status409Conflict,
                "Conflict",
                exception.Message,
                "https://tools.ietf.org/html/rfc9110#section-15.5.10"),
            ForbiddenAccessException => CreateProblem(
                StatusCodes.Status403Forbidden,
                "Forbidden",
                exception.Message,
                "https://tools.ietf.org/html/rfc9110#section-15.5.4"),
            ServiceUnavailableException => CreateProblem(
                StatusCodes.Status503ServiceUnavailable,
                "Service Unavailable",
                exception.Message,
                "https://tools.ietf.org/html/rfc9110#section-15.6.4"),
            _ => CreateProblem(
                StatusCodes.Status500InternalServerError,
                "Server Error",
                "An unexpected error occurred.",
                "https://tools.ietf.org/html/rfc9110#section-15.6.1")
        };
    }

    private static ProblemDetails CreateValidationProblem(RequestValidationException exception)
    {
        return new ValidationProblemDetails(
            new Dictionary<string, string[]>(exception.Errors, StringComparer.Ordinal))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation Failed",
            Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
        };
    }

    private static ProblemDetails CreateProblem(
        int status,
        string title,
        string detail,
        string type)
    {
        return new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = type
        };
    }
}
