using LegalAI.Application.Auth.DTOs;

namespace LegalAI.Application.Auth;

public interface IAuthService
{
    Task<RegistrationResponse> RegisterClientAsync(
        RegisterClientRequest request,
        CancellationToken cancellationToken = default);

    Task<RegistrationResponse> RegisterLawyerAsync(
        RegisterLawyerRequest request,
        CancellationToken cancellationToken = default);

    Task<TokenResponse> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<TokenResponse> RefreshTokenAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task RevokeRefreshTokenAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task RequestPasswordResetAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default);

    Task ResetPasswordAsync(
        ResetPasswordRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
