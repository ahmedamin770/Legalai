using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LegalAI.Application.Auth.Models;
using LegalAI.Application.Common.Authorization;
using LegalAI.Core.Enums;
using LegalAI.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LegalAI.Infrastructure.IntegrationTests.Identity;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public void CreateAccessToken_LawyerSubject_ContainsIdentityRoleAndApprovalClaims()
    {
        var now = new DateTimeOffset(2026, 8, 18, 12, 0, 0, TimeSpan.Zero);
        var options = Options.Create(new JwtOptions
        {
            Issuer = "LegalAI.Tests",
            Audience = "LegalAI.TestClient",
            SigningKey = "A_secure_test_signing_key_that_is_long_enough_123456789",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7
        });
        var service = new JwtTokenService(options, new StubTimeProvider(now));
        var userId = Guid.NewGuid();
        var subject = new TokenSubject(
            userId,
            "Ahmed Mohamed",
            "lawyer@example.com",
            "test-security-stamp",
            [RoleNames.Lawyer],
            LawyerApprovalStatus.Pending);

        var result = service.CreateAccessToken(subject);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);

        Assert.Equal(now.AddMinutes(15), result.ExpiresAt);
        Assert.Equal("LegalAI.Tests", token.Issuer);
        Assert.Contains("LegalAI.TestClient", token.Audiences);
        Assert.Contains(token.Claims, claim =>
            claim.Type == ClaimTypes.Role && claim.Value == RoleNames.Lawyer);
        Assert.Contains(token.Claims, claim =>
            claim.Type == "lawyer_status" && claim.Value == LawyerApprovalStatus.Pending.ToString());
        Assert.Contains(token.Claims, claim =>
            claim.Type == JwtRegisteredClaimNames.Sub && claim.Value == userId.ToString());
        Assert.Contains(token.Claims, claim =>
            claim.Type == CustomClaimTypes.SecurityStamp
            && claim.Value == "test-security-stamp");

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.Value.Issuer,
            ValidateAudience = true,
            ValidAudience = options.Value.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(options.Value.SigningKey)),
            ValidateLifetime = false,
            RoleClaimType = ClaimTypes.Role
        };
        var principal = new JwtSecurityTokenHandler().ValidateToken(
            result.Token,
            validationParameters,
            out _);

        Assert.True(principal.IsInRole(RoleNames.Lawyer));
    }

    private sealed class StubTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
