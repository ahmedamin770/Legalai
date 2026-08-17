using LegalAI.Core.Enums;

namespace LegalAI.Application.Auth.DTOs;

public sealed record CurrentUserResponse(
    Guid UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    IReadOnlyCollection<string> Roles,
    bool IsActive,
    LawyerApprovalStatus? LawyerApprovalStatus);
