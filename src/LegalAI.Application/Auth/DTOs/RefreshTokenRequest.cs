using System.ComponentModel.DataAnnotations;

namespace LegalAI.Application.Auth.DTOs;

public sealed class RefreshTokenRequest
{
    [Required]
    [StringLength(512)]
    public string RefreshToken { get; init; } = string.Empty;
}
