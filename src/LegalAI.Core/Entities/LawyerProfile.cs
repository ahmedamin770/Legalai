using LegalAI.Core.Enums;

namespace LegalAI.Core.Entities;

public sealed class LawyerProfile
{
    private LawyerProfile()
    {
    }

    public LawyerProfile(
        Guid userId,
        string barRegistrationNumber,
        string? registrationLevel,
        DateTimeOffset submittedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(barRegistrationNumber);

        Id = Guid.NewGuid();
        UserId = userId;
        BarRegistrationNumber = barRegistrationNumber;
        RegistrationLevel = registrationLevel;
        ApprovalStatus = LawyerApprovalStatus.Pending;
        SubmittedAt = submittedAt;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string BarRegistrationNumber { get; private set; } = string.Empty;

    public string? RegistrationLevel { get; private set; }

    public LawyerApprovalStatus ApprovalStatus { get; private set; }

    public DateTimeOffset SubmittedAt { get; private set; }

    public DateTimeOffset? ReviewedAt { get; private set; }

    public Guid? ReviewedByAdminId { get; private set; }

    public string? ReviewNote { get; private set; }

    public void Approve(Guid adminId, DateTimeOffset reviewedAt, string? reviewNote = null)
    {
        EnsureStatus(LawyerApprovalStatus.Pending, "Only pending lawyer applications can be approved.");
        ApplyReview(LawyerApprovalStatus.Approved, adminId, reviewedAt, reviewNote);
    }

    public void Reject(Guid adminId, DateTimeOffset reviewedAt, string? reviewNote = null)
    {
        EnsureStatus(LawyerApprovalStatus.Pending, "Only pending lawyer applications can be rejected.");
        ApplyReview(LawyerApprovalStatus.Rejected, adminId, reviewedAt, reviewNote);
    }

    public void Suspend(Guid adminId, DateTimeOffset reviewedAt, string? reviewNote = null)
    {
        EnsureStatus(LawyerApprovalStatus.Approved, "Only approved lawyers can be suspended.");
        ApplyReview(LawyerApprovalStatus.Suspended, adminId, reviewedAt, reviewNote);
    }

    private void ApplyReview(
        LawyerApprovalStatus status,
        Guid adminId,
        DateTimeOffset reviewedAt,
        string? reviewNote)
    {
        if (adminId == Guid.Empty)
        {
            throw new ArgumentException("The reviewing admin is required.", nameof(adminId));
        }

        ApprovalStatus = status;
        ReviewedByAdminId = adminId;
        ReviewedAt = reviewedAt;
        ReviewNote = string.IsNullOrWhiteSpace(reviewNote) ? null : reviewNote.Trim();
    }

    private void EnsureStatus(LawyerApprovalStatus requiredStatus, string message)
    {
        if (ApprovalStatus != requiredStatus)
        {
            throw new InvalidOperationException(message);
        }
    }
}
