using LegalAI.Core.Enums;

namespace LegalAI.Application.Auth.Models;

public sealed record TokenSubject(
    Guid UserId,
    string FullName,
    string Email,
    string SecurityStamp,
    IReadOnlyCollection<string> Roles,
    LawyerApprovalStatus? LawyerApprovalStatus);
