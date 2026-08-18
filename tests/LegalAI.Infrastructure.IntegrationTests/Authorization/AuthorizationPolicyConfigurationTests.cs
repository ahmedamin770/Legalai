using LegalAI.Application.Common.Authorization;
using LegalAI.Infrastructure.Authorization;
using LegalAI.Infrastructure.DependencyInjection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LegalAI.Infrastructure.IntegrationTests.Authorization;

public sealed class AuthorizationPolicyConfigurationTests
{
    [Fact]
    public void AddInfrastructure_ConfiguresSecureFallbackAndRolePolicies()
    {
        using var serviceProvider = CreateServiceProvider();
        var options = serviceProvider.GetRequiredService<IOptions<AuthorizationOptions>>().Value;

        Assert.NotNull(options.FallbackPolicy);
        Assert.Contains(
            options.FallbackPolicy.Requirements,
            requirement => requirement is DenyAnonymousAuthorizationRequirement);

        AssertPolicyRequiresRole(options, AuthorizationPolicies.ClientOnly, RoleNames.Client);
        AssertPolicyRequiresRole(options, AuthorizationPolicies.LawyerOnly, RoleNames.Lawyer);
        AssertPolicyRequiresRole(options, AuthorizationPolicies.AdminOnly, RoleNames.Admin);

        var approvedLawyerPolicy = options.GetPolicy(AuthorizationPolicies.ApprovedLawyer);
        Assert.NotNull(approvedLawyerPolicy);
        Assert.Contains(
            approvedLawyerPolicy.Requirements,
            requirement => requirement is ApprovedLawyerRequirement);
        Assert.Contains(
            approvedLawyerPolicy.Requirements.OfType<RolesAuthorizationRequirement>(),
            requirement => requirement.AllowedRoles.Contains(RoleNames.Lawyer));
    }

    private static ServiceProvider CreateServiceProvider()
    {
        var configuration = new ConfigurationManager
        {
            ["ConnectionStrings:DefaultConnection"] =
                "Host=localhost;Port=5432;Database=legalai;Username=legalai;Password=test",
            ["Jwt:Issuer"] = "LegalAI.Tests",
            ["Jwt:Audience"] = "LegalAI.TestClient",
            ["Jwt:SigningKey"] = "A_secure_test_signing_key_that_is_long_enough_123456789",
            ["Jwt:AccessTokenMinutes"] = "15",
            ["Jwt:RefreshTokenDays"] = "7",
            ["PasswordReset:FrontendUrl"] = "https://client.test/reset-password",
            ["PasswordReset:TokenLifespanMinutes"] = "30",
            ["Smtp:Enabled"] = "false"
        };
        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);

        return services.BuildServiceProvider();
    }

    private static void AssertPolicyRequiresRole(
        AuthorizationOptions options,
        string policyName,
        string roleName)
    {
        var policy = options.GetPolicy(policyName);

        Assert.NotNull(policy);
        Assert.Contains(
            policy.Requirements.OfType<RolesAuthorizationRequirement>(),
            requirement => requirement.AllowedRoles.Contains(roleName));
    }
}
