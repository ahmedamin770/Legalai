using System.ComponentModel.DataAnnotations;

namespace LegalAI.Application.Lawyers.DTOs;

public sealed class ReviewLawyerRequest
{
    [StringLength(1000)]
    public string? Note { get; init; }
}
