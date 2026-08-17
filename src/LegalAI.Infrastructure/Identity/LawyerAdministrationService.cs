using LegalAI.Application.Common.Exceptions;
using LegalAI.Application.Common.Interfaces;
using LegalAI.Application.Lawyers;
using LegalAI.Application.Lawyers.DTOs;
using LegalAI.Core.Entities;
using LegalAI.Core.Enums;
using LegalAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LegalAI.Infrastructure.Identity;

public sealed class LawyerAdministrationService(
    ApplicationDbContext dbContext,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ILawyerAdministrationService
{
    public async Task<IReadOnlyCollection<LawyerResponse>> GetLawyersAsync(
        LawyerApprovalStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.LawyerProfiles.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(profile => profile.ApprovalStatus == status.Value);
        }

        return await Project(query.OrderByDescending(profile => profile.SubmittedAt))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<LawyerResponse> GetLawyerAsync(
        Guid lawyerId,
        CancellationToken cancellationToken = default)
    {
        return await Project(dbContext.LawyerProfiles.AsNoTracking()
                .Where(profile => profile.Id == lawyerId))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw NotFoundException.For<LawyerProfile>(lawyerId);
    }

    public Task<LawyerResponse> ApproveAsync(
        Guid lawyerId,
        ReviewLawyerRequest request,
        CancellationToken cancellationToken = default)
    {
        return ReviewAsync(
            lawyerId,
            (profile, adminId, reviewedAt) => profile.Approve(adminId, reviewedAt, request.Note),
            deactivateUser: false,
            cancellationToken);
    }

    public Task<LawyerResponse> RejectAsync(
        Guid lawyerId,
        ReviewLawyerRequest request,
        CancellationToken cancellationToken = default)
    {
        return ReviewAsync(
            lawyerId,
            (profile, adminId, reviewedAt) => profile.Reject(adminId, reviewedAt, request.Note),
            deactivateUser: false,
            cancellationToken);
    }

    public Task<LawyerResponse> SuspendAsync(
        Guid lawyerId,
        ReviewLawyerRequest request,
        CancellationToken cancellationToken = default)
    {
        return ReviewAsync(
            lawyerId,
            (profile, adminId, reviewedAt) => profile.Suspend(adminId, reviewedAt, request.Note),
            deactivateUser: true,
            cancellationToken);
    }

    private async Task<LawyerResponse> ReviewAsync(
        Guid lawyerId,
        Action<LawyerProfile, Guid, DateTimeOffset> review,
        bool deactivateUser,
        CancellationToken cancellationToken)
    {
        var adminId = currentUser.UserId
            ?? throw new ForbiddenAccessException("An authenticated admin is required.");
        var profile = await dbContext.LawyerProfiles
            .SingleOrDefaultAsync(item => item.Id == lawyerId, cancellationToken)
            ?? throw NotFoundException.For<LawyerProfile>(lawyerId);

        try
        {
            review(profile, adminId, timeProvider.GetUtcNow());
        }
        catch (InvalidOperationException exception)
        {
            throw new ConflictException(exception.Message);
        }

        if (deactivateUser)
        {
            var user = await dbContext.Users.SingleAsync(
                item => item.Id == profile.UserId,
                cancellationToken);
            user.IsActive = false;

            var activeTokens = await dbContext.RefreshTokens
                .Where(token => token.UserId == user.Id && token.RevokedAt == null)
                .ToArrayAsync(cancellationToken);
            foreach (var token in activeTokens)
            {
                token.RevokedAt = timeProvider.GetUtcNow();
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetLawyerAsync(lawyerId, cancellationToken);
    }

    private IQueryable<LawyerResponse> Project(IQueryable<LawyerProfile> profiles)
    {
        return from profile in profiles
               join user in dbContext.Users.AsNoTracking() on profile.UserId equals user.Id
               select new LawyerResponse(
                   profile.Id,
                   profile.UserId,
                   user.FullName,
                   user.Email ?? string.Empty,
                   user.PhoneNumber,
                   profile.BarRegistrationNumber,
                   profile.RegistrationLevel,
                   profile.ApprovalStatus,
                   profile.SubmittedAt,
                   profile.ReviewedAt,
                   profile.ReviewedByAdminId,
                   profile.ReviewNote,
                   user.IsActive);
    }
}
