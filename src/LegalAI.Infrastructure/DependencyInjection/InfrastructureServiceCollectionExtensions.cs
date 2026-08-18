using System.Security.Claims;
using System.Text;
using LegalAI.Application.Auth;
using LegalAI.Application.Common.Authorization;
using LegalAI.Application.Lawyers;
using LegalAI.Infrastructure.Authorization;
using LegalAI.Infrastructure.Email;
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

        services.AddDataProtection()
            .SetApplicationName("LegalAI");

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
        services
            .AddOptions<PasswordResetOptions>()
            .Bind(configuration.GetSection(PasswordResetOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.Configure<DataProtectionTokenProviderOptions>(options =>
        {
            var passwordResetOptions = configuration
                .GetSection(PasswordResetOptions.SectionName)
                .Get<PasswordResetOptions>()
                ?? throw new InvalidOperationException("Password reset configuration is missing.");
            options.TokenLifespan = TimeSpan.FromMinutes(passwordResetOptions.TokenLifespanMinutes);
        });
        services
            .AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .Validate(options => !options.Enabled
                || (!string.IsNullOrWhiteSpace(options.Host)
                    && !string.IsNullOrWhiteSpace(options.FromEmail)
                    && !string.IsNullOrWhiteSpace(options.FromName)
                    && options.Port is >= 1 and <= 65535
                    && new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                        .IsValid(options.FromEmail)
                    && (string.IsNullOrWhiteSpace(options.Username)
                        == string.IsNullOrWhiteSpace(options.Password))),
                "Valid SMTP settings and matching username/password values are required when SMTP is enabled.")
            .ValidateOnStart();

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
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        var tokenSecurityStamp = context.Principal?
                            .FindFirstValue(CustomClaimTypes.SecurityStamp);

                        if (!Guid.TryParse(userIdValue, out var userId)
                            || string.IsNullOrWhiteSpace(tokenSecurityStamp))
                        {
                            context.Fail("The access token is invalid.");
                            return;
                        }

                        var dbContext = context.HttpContext.RequestServices
                            .GetRequiredService<ApplicationDbContext>();
                        var userState = await dbContext.Users
                            .AsNoTracking()
                            .Where(user => user.Id == userId)
                            .Select(user => new { user.IsActive, user.SecurityStamp })
                            .SingleOrDefaultAsync(context.HttpContext.RequestAborted);

                        if (userState is null
                            || !userState.IsActive
                            || !string.Equals(
                                userState.SecurityStamp,
                                tokenSecurityStamp,
                                StringComparison.Ordinal))
                        {
                            context.Fail("The access token is no longer valid.");
                        }
                    }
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
        services.AddScoped<IPasswordResetEmailSender, SmtpPasswordResetEmailSender>();
        services.AddScoped<ILawyerAdministrationService, LawyerAdministrationService>();
        services.AddScoped<AdminBootstrapper>();

        services
            .AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>("postgresql");

        return services;
    }
}
