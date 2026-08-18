using System.ComponentModel.DataAnnotations;

namespace LegalAI.Infrastructure.Identity;

public sealed class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    [Required]
    [Url]
    public string FrontendUrl { get; init; } = string.Empty;

    [Range(5, 1440)]
    public int TokenLifespanMinutes { get; init; } = 30;
}
