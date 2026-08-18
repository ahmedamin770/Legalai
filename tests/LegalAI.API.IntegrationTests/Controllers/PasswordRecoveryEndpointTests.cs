using LegalAI.API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace LegalAI.API.IntegrationTests.Controllers;

public sealed class PasswordRecoveryEndpointTests
{
    [Theory]
    [InlineData(nameof(AuthController.ForgotPassword))]
    [InlineData(nameof(AuthController.ResetPassword))]
    public void PasswordRecoveryEndpoint_IsAnonymousAndRateLimited(string methodName)
    {
        var method = typeof(AuthController).GetMethod(methodName);

        Assert.NotNull(method);
        Assert.NotNull(method.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true)
            .SingleOrDefault());
        var rateLimit = Assert.Single(method.GetCustomAttributes(
            typeof(EnableRateLimitingAttribute),
            inherit: true).Cast<EnableRateLimitingAttribute>());
        Assert.Equal("PasswordRecovery", rateLimit.PolicyName);
    }
}
