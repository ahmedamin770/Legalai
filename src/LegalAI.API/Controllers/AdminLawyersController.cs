using LegalAI.Application.Common.Authorization;
using LegalAI.Application.Lawyers;
using LegalAI.Application.Lawyers.DTOs;
using LegalAI.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LegalAI.API.Controllers;

[ApiController]
[Route("api/admin/lawyers")]
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public sealed class AdminLawyersController(ILawyerAdministrationService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<LawyerResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<LawyerResponse>>> GetLawyers(
        [FromQuery] LawyerApprovalStatus? status,
        CancellationToken cancellationToken)
    {
        return Ok(await service.GetLawyersAsync(status, cancellationToken));
    }

    [HttpGet("{lawyerId:guid}")]
    [ProducesResponseType<LawyerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LawyerResponse>> GetLawyer(
        Guid lawyerId,
        CancellationToken cancellationToken)
    {
        return Ok(await service.GetLawyerAsync(lawyerId, cancellationToken));
    }

    [HttpPost("{lawyerId:guid}/approve")]
    public async Task<ActionResult<LawyerResponse>> Approve(
        Guid lawyerId,
        ReviewLawyerRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await service.ApproveAsync(lawyerId, request, cancellationToken));
    }

    [HttpPost("{lawyerId:guid}/reject")]
    public async Task<ActionResult<LawyerResponse>> Reject(
        Guid lawyerId,
        ReviewLawyerRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await service.RejectAsync(lawyerId, request, cancellationToken));
    }

    [HttpPost("{lawyerId:guid}/suspend")]
    public async Task<ActionResult<LawyerResponse>> Suspend(
        Guid lawyerId,
        ReviewLawyerRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await service.SuspendAsync(lawyerId, request, cancellationToken));
    }
}
