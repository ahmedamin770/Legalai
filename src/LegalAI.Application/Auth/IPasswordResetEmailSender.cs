namespace LegalAI.Application.Auth;

public interface IPasswordResetEmailSender
{
    bool IsConfigured { get; }

    Task SendAsync(
        string recipientEmail,
        string recipientName,
        string resetLink,
        CancellationToken cancellationToken = default);
}
