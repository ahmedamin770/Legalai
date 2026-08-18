using System.Net;
using LegalAI.Application.Auth;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LegalAI.Infrastructure.Email;

public sealed class SmtpPasswordResetEmailSender(IOptions<SmtpOptions> options)
    : IPasswordResetEmailSender
{
    private readonly SmtpOptions _options = options.Value;

    public bool IsConfigured => _options.Enabled;

    public async Task SendAsync(
        string recipientEmail,
        string recipientName,
        string resetLink,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("SMTP email delivery is not configured.");
        }

        var safeName = WebUtility.HtmlEncode(recipientName);
        var safeLink = WebUtility.HtmlEncode(resetLink);
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromEmail));
        message.To.Add(new MailboxAddress(recipientName, recipientEmail));
        message.Subject = "Reset your LegalAI password";
        message.Body = new BodyBuilder
        {
            HtmlBody = $"""
                <p>Hello {safeName},</p>
                <p>We received a request to reset your LegalAI password.</p>
                <p><a href="{safeLink}">Reset your password</a></p>
                <p>If you did not request this change, you can ignore this email.</p>
                """,
            TextBody = $"""
                Hello {recipientName},

                We received a request to reset your LegalAI password.
                Open this link to continue: {resetLink}

                If you did not request this change, you can ignore this email.
                """
        }.ToMessageBody();

        using var client = new SmtpClient();
        var socketOptions = _options.UseSsl
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;

        await client.ConnectAsync(
            _options.Host,
            _options.Port,
            socketOptions,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            await client.AuthenticateAsync(
                _options.Username,
                _options.Password!,
                cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}
