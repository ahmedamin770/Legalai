using System.ComponentModel.DataAnnotations;

namespace LegalAI.Application.Auth.DTOs;

public sealed class RegisterLawyerRequest
{
    [Required]
    [StringLength(200)]
    public string FullName { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Phone]
    [StringLength(30)]
    public string? PhoneNumber { get; init; }

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string BarRegistrationNumber { get; init; } = string.Empty;

    [StringLength(100)]
    public string? RegistrationLevel { get; init; }
}
