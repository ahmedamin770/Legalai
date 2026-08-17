using LegalAI.Application.Auth;
using LegalAI.Application.Auth.DTOs;
using LegalAI.Application.Common.Exceptions;
using LegalAI.Application.Common.Interfaces;
using LegalAI.Core.Enums;
using LegalAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LegalAI.Infrastructure.Identity;

public sealed class IdentityAccountService(
    ICurrentUser currentUser,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext) : IAccountService
{
    public async Task<CurrentUserResponse> GetCurrentUserAsync(
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            throw new AuthenticationFailedException();
        }

        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            throw new AuthenticationFailedException();
        }

        if (!user.IsActive)
        {
            throw new ForbiddenAccessException("This account is inactive.");
        }

        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        var approvalStatus = await dbContext.LawyerProfiles
            .Where(profile => profile.UserId == user.Id)
            .Select(profile => (LawyerApprovalStatus?)profile.ApprovalStatus)
            .SingleOrDefaultAsync(cancellationToken);

        return new CurrentUserResponse(
            user.Id,
            user.FullName,
            user.Email!,
            user.PhoneNumber,
            roles,
            user.IsActive,
            approvalStatus);
    }
}
