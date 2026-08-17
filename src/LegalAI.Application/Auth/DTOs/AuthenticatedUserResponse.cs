using LegalAI.Core.Enums;

namespace LegalAI.Application.Auth.DTOs;

public sealed record AuthenticatedUserResponse(
    Guid UserId,
    string FullName,
    string Email,
    IReadOnlyCollection<string> Roles,
    LawyerApprovalStatus? LawyerApprovalStatus);
