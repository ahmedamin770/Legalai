using LegalAI.Application.Common.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LegalAI.Infrastructure.Identity;

public sealed class AdminBootstrapper(
    UserManager<ApplicationUser> userManager,
    IOptions<AdminBootstrapOptions> options,
    TimeProvider timeProvider,
    ILogger<AdminBootstrapper> logger)
{
    public async Task InitializeAsync()
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return;
        }

        Validate(settings);

        var existingUser = await userManager.FindByEmailAsync(settings.Email.Trim());
        if (existingUser is not null)
        {
            if (!await userManager.IsInRoleAsync(existingUser, RoleNames.Admin))
            {
                throw new InvalidOperationException(
                    "Admin bootstrap email already belongs to a non-admin account.");
            }

            logger.LogInformation("Admin bootstrap skipped because the admin account already exists.");
            return;
        }

        var admin = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FullName = settings.FullName.Trim(),
            Email = settings.Email.Trim(),
            UserName = settings.Email.Trim(),
            EmailConfirmed = true,
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow()
        };

        EnsureSucceeded(await userManager.CreateAsync(admin, settings.Password));
        EnsureSucceeded(await userManager.AddToRoleAsync(admin, RoleNames.Admin));
        logger.LogInformation("The initial admin account was created successfully.");
    }

    private static void Validate(AdminBootstrapOptions settings)
    {
        if (string.IsNullOrWhiteSpace(settings.FullName)
            || string.IsNullOrWhiteSpace(settings.Email)
            || string.IsNullOrWhiteSpace(settings.Password))
        {
            throw new InvalidOperationException(
                "AdminBootstrap FullName, Email, and Password are required when bootstrap is enabled.");
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(
                " ",
                result.Errors.Select(error => error.Description)));
        }
    }
}
