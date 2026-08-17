using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LegalAI.API.Infrastructure;
using LegalAI.Application.Common.Authorization;
using Microsoft.AspNetCore.Http;

namespace LegalAI.API.IntegrationTests.Infrastructure;

public sealed class CurrentUserTests
{
    [Fact]
    public void AuthenticatedPrincipal_ExposesIdentityClaims()
    {
        var userId = Guid.NewGuid();
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, "client@example.com"),
            new Claim(ClaimTypes.Role, RoleNames.Client)
        };
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
        };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var currentUser = new CurrentUser(accessor);

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal(userId, currentUser.UserId);
        Assert.Equal("client@example.com", currentUser.Email);
        Assert.Equal(RoleNames.Client, Assert.Single(currentUser.Roles));
    }

    [Fact]
    public void AnonymousPrincipal_HasNoCurrentIdentity()
    {
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext()
        };
        var currentUser = new CurrentUser(accessor);

        Assert.False(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
        Assert.Empty(currentUser.Roles);
    }
}
