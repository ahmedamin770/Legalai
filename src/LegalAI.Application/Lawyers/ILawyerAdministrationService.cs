using LegalAI.Application.Lawyers.DTOs;
using LegalAI.Core.Enums;

namespace LegalAI.Application.Lawyers;

public interface ILawyerAdministrationService
{
    Task<IReadOnlyCollection<LawyerResponse>> GetLawyersAsync(
        LawyerApprovalStatus? status,
        CancellationToken cancellationToken = default);

    Task<LawyerResponse> GetLawyerAsync(
        Guid lawyerId,
        CancellationToken cancellationToken = default);

    Task<LawyerResponse> ApproveAsync(
        Guid lawyerId,
        ReviewLawyerRequest request,
        CancellationToken cancellationToken = default);

    Task<LawyerResponse> RejectAsync(
        Guid lawyerId,
        ReviewLawyerRequest request,
        CancellationToken cancellationToken = default);

    Task<LawyerResponse> SuspendAsync(
        Guid lawyerId,
        ReviewLawyerRequest request,
        CancellationToken cancellationToken = default);
}
