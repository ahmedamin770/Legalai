using System.Security.Claims;
using System.Text;
using LegalAI.Application.Auth;
using LegalAI.Application.Common.Authorization;
using LegalAI.Application.Lawyers;
using LegalAI.Infrastructure.Authorization;
using LegalAI.Infrastructure.Identity;
using LegalAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace LegalAI.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions => npgsqlOptions.UseVector()));

        services.AddDataProtection();

        services
            .AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<IdentityOptions>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredUniqueChars = 1;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        });

        services.AddSingleton(TimeProvider.System);
        services.Configure<AdminBootstrapOptions>(
            configuration.GetSection(AdminBootstrapOptions.SectionName));
        services
            .AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var jwtOptions = configuration
            .GetSection(JwtOptions.SectionName)
            .Get<JwtOptions>()
            ?? throw new InvalidOperationException("JWT configuration is missing.");

        ArgumentException.ThrowIfNullOrWhiteSpace(jwtOptions.SigningKey);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
            options.AddPolicy(
                AuthorizationPolicies.ClientOnly,
                policy => policy.RequireRole(RoleNames.Client));
            options.AddPolicy(
                AuthorizationPolicies.LawyerOnly,
                policy => policy.RequireRole(RoleNames.Lawyer));
            options.AddPolicy(
                AuthorizationPolicies.AdminOnly,
                policy => policy.RequireRole(RoleNames.Admin));
            options.AddPolicy(
                AuthorizationPolicies.ApprovedLawyer,
                policy =>
                {
                    policy.RequireRole(RoleNames.Lawyer);
                    policy.AddRequirements(new ApprovedLawyerRequirement());
                });
        });
        services.AddScoped<IAuthorizationHandler, ApprovedLawyerAuthorizationHandler>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<IAuthService, IdentityAuthService>();
        services.AddScoped<IAccountService, IdentityAccountService>();
        services.AddScoped<ILawyerAdministrationService, LawyerAdministrationService>();
        services.AddScoped<AdminBootstrapper>();

        services
            .AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>("postgresql");

        return services;
    }
}
