using LegalAI.Application.Common.Interfaces;
using LegalAI.Core.Enums;
using LegalAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace LegalAI.Infrastructure.Authorization;

public sealed class ApprovedLawyerAuthorizationHandler(
    ICurrentUser currentUser,
    ApplicationDbContext dbContext)
    : AuthorizationHandler<ApprovedLawyerRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ApprovedLawyerRequirement requirement)
    {
        if (currentUser.UserId is not { } userId)
        {
            return;
        }

        var isApprovedActiveLawyer = await dbContext.LawyerProfiles
            .Where(profile => profile.UserId == userId
                              && profile.ApprovalStatus == LawyerApprovalStatus.Approved)
            .Join(
                dbContext.Users.Where(user => user.IsActive),
                profile => profile.UserId,
                user => user.Id,
                (_, _) => true)
            .AnyAsync();

        if (isApprovedActiveLawyer)
        {
            context.Succeed(requirement);
        }
    }
}
