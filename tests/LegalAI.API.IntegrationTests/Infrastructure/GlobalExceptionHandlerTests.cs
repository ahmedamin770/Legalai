using LegalAI.API.Infrastructure;
using LegalAI.Application.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace LegalAI.API.IntegrationTests.Infrastructure;

public sealed class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_ValidationException_ReturnsValidationProblem()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["message"] = ["Message is required."]
        };
        var service = new CapturingProblemDetailsService();
        var handler = CreateHandler(service);
        var httpContext = new DefaultHttpContext();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new RequestValidationException(errors),
            CancellationToken.None);

        var problem = Assert.IsType<ValidationProblemDetails>(service.ProblemDetails);
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
        Assert.Equal("Message is required.", Assert.Single(problem.Errors["message"]));
    }

    [Fact]
    public async Task TryHandleAsync_NotFoundException_ReturnsNotFoundProblem()
    {
        var service = new CapturingProblemDetailsService();
        var handler = CreateHandler(service);
        var httpContext = new DefaultHttpContext();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new NotFoundException("Conversation was not found."),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status404NotFound, httpContext.Response.StatusCode);
        Assert.Equal("Conversation was not found.", service.ProblemDetails?.Detail);
    }

    [Fact]
    public async Task TryHandleAsync_UnexpectedException_DoesNotExposeInternalDetails()
    {
        var service = new CapturingProblemDetailsService();
        var handler = CreateHandler(service);
        var httpContext = new DefaultHttpContext();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new InvalidOperationException("Sensitive internal details."),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        Assert.Equal("An unexpected error occurred.", service.ProblemDetails?.Detail);
        Assert.DoesNotContain("Sensitive", service.ProblemDetails?.Detail);
    }

    [Fact]
    public async Task TryHandleAsync_ServiceUnavailableException_ReturnsServiceUnavailableProblem()
    {
        var service = new CapturingProblemDetailsService();
        var handler = CreateHandler(service);
        var httpContext = new DefaultHttpContext();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new ServiceUnavailableException("Email delivery is unavailable."),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, httpContext.Response.StatusCode);
        Assert.Equal("Service Unavailable", service.ProblemDetails?.Title);
    }

    private static GlobalExceptionHandler CreateHandler(IProblemDetailsService service)
    {
        return new GlobalExceptionHandler(service, NullLogger<GlobalExceptionHandler>.Instance);
    }

    private sealed class CapturingProblemDetailsService : IProblemDetailsService
    {
        public ProblemDetails? ProblemDetails { get; private set; }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            ProblemDetails = context.ProblemDetails;
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            ProblemDetails = context.ProblemDetails;
            return ValueTask.FromResult(true);
        }
    }
}
