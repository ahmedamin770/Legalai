using System.ComponentModel.DataAnnotations;

namespace LegalAI.Application.Auth.DTOs;

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;
}
