using LegalAI.Core.Enums;

namespace LegalAI.Application.Auth.DTOs;

public sealed record RegistrationResponse(
    Guid UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    LawyerApprovalStatus? LawyerApprovalStatus);
