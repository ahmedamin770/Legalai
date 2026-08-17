using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;

namespace LegalAI.API.Infrastructure;

public sealed class ApiAuthorizationMiddlewareResultHandler(
    IProblemDetailsService problemDetailsService) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _fallbackHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged)
        {
            await WriteProblemDetailsAsync(
                context,
                StatusCodes.Status401Unauthorized,
                "Authentication Required",
                "A valid access token is required.",
                "https://tools.ietf.org/html/rfc9110#section-15.5.2");
            return;
        }

        if (authorizeResult.Forbidden)
        {
            await WriteProblemDetailsAsync(
                context,
                StatusCodes.Status403Forbidden,
                "Forbidden",
                "You do not have permission to access this resource.",
                "https://tools.ietf.org/html/rfc9110#section-15.5.4");
            return;
        }

        await _fallbackHandler.HandleAsync(next, context, policy, authorizeResult);
    }

    private async Task WriteProblemDetailsAsync(
        HttpContext context,
        int status,
        string title,
        string detail,
        string type)
    {
        context.Response.StatusCode = status;

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Type = type
            }
        });
    }
}
