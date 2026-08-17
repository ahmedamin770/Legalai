using LegalAI.Core.Entities;
using LegalAI.Core.Enums;

namespace LegalAI.Core.Tests.Entities;

public sealed class LawyerProfileTests
{
    [Fact]
    public void Constructor_ValidData_CreatesPendingProfile()
    {
        var userId = Guid.NewGuid();
        var submittedAt = DateTimeOffset.UtcNow;

        var profile = new LawyerProfile(
            userId,
            "BAR-12345",
            "Appeal",
            submittedAt);

        Assert.NotEqual(Guid.Empty, profile.Id);
        Assert.Equal(userId, profile.UserId);
        Assert.Equal(LawyerApprovalStatus.Pending, profile.ApprovalStatus);
        Assert.Equal(submittedAt, profile.SubmittedAt);
        Assert.Null(profile.ReviewedAt);
        Assert.Null(profile.ReviewedByAdminId);
    }

    [Fact]
    public void Constructor_EmptyBarRegistrationNumber_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new LawyerProfile(
            Guid.NewGuid(),
            " ",
            null,
            DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Approve_PendingProfile_RecordsAdminReview()
    {
        var profile = CreateProfile();
        var adminId = Guid.NewGuid();
        var reviewedAt = DateTimeOffset.UtcNow;

        profile.Approve(adminId, reviewedAt, "  Documents verified.  ");

        Assert.Equal(LawyerApprovalStatus.Approved, profile.ApprovalStatus);
        Assert.Equal(adminId, profile.ReviewedByAdminId);
        Assert.Equal(reviewedAt, profile.ReviewedAt);
        Assert.Equal("Documents verified.", profile.ReviewNote);
    }

    [Fact]
    public void Reject_ApprovedProfile_ThrowsInvalidOperationException()
    {
        var profile = CreateProfile();
        profile.Approve(Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() =>
            profile.Reject(Guid.NewGuid(), DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Suspend_ApprovedProfile_ChangesStatusToSuspended()
    {
        var profile = CreateProfile();
        profile.Approve(Guid.NewGuid(), DateTimeOffset.UtcNow);

        profile.Suspend(Guid.NewGuid(), DateTimeOffset.UtcNow, "Policy violation");

        Assert.Equal(LawyerApprovalStatus.Suspended, profile.ApprovalStatus);
    }

    [Fact]
    public void Suspend_PendingProfile_ThrowsInvalidOperationException()
    {
        var profile = CreateProfile();

        Assert.Throws<InvalidOperationException>(() =>
            profile.Suspend(Guid.NewGuid(), DateTimeOffset.UtcNow));
    }

    private static LawyerProfile CreateProfile()
    {
        return new LawyerProfile(
            Guid.NewGuid(),
            "BAR-12345",
            "Appeal",
            DateTimeOffset.UtcNow);
    }
}
