using LegalAI.Core.Enums;

namespace LegalAI.Application.Lawyers.DTOs;

public sealed record LawyerResponse(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string BarRegistrationNumber,
    string? RegistrationLevel,
    LawyerApprovalStatus ApprovalStatus,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? ReviewedAt,
    Guid? ReviewedByAdminId,
    string? ReviewNote,
    bool IsActive);
