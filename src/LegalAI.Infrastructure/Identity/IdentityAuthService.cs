using System.Security.Cryptography;
using System.Text;
using LegalAI.Application.Auth;
using LegalAI.Application.Auth.DTOs;
using LegalAI.Application.Auth.Models;
using LegalAI.Application.Common.Authorization;
using LegalAI.Application.Common.Exceptions;
using LegalAI.Core.Entities;
using LegalAI.Core.Enums;
using LegalAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

namespace LegalAI.Infrastructure.Identity;

public sealed class IdentityAuthService(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext,
    ITokenService tokenService,
    IPasswordResetEmailSender passwordResetEmailSender,
    IOptions<JwtOptions> jwtOptions,
    IOptions<PasswordResetOptions> passwordResetOptions,
    TimeProvider timeProvider) : IAuthService
{
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;
    private readonly PasswordResetOptions _passwordResetOptions = passwordResetOptions.Value;

    public async Task<RegistrationResponse> RegisterClientAsync(
        RegisterClientRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeRequired(request.Email);
        var fullName = NormalizeRequired(request.FullName);

        await EnsureEmailIsAvailableAsync(email, cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var user = CreateUser(fullName, email, request.PhoneNumber);

            EnsureIdentitySucceeded(await userManager.CreateAsync(user, request.Password));
            EnsureIdentitySucceeded(await userManager.AddToRoleAsync(user, RoleNames.Client));

            await transaction.CommitAsync(cancellationToken);

            return CreateResponse(user, RoleNames.Client, null);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            throw new ConflictException("An account with this email already exists.");
        }
    }

    public async Task<RegistrationResponse> RegisterLawyerAsync(
        RegisterLawyerRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeRequired(request.Email);
        var fullName = NormalizeRequired(request.FullName);
        var barRegistrationNumber = NormalizeRequired(request.BarRegistrationNumber);
        var registrationLevel = NormalizeOptional(request.RegistrationLevel);

        await EnsureEmailIsAvailableAsync(email, cancellationToken);

        if (await dbContext.LawyerProfiles.AnyAsync(
                profile => profile.BarRegistrationNumber == barRegistrationNumber,
                cancellationToken))
        {
            throw new ConflictException("A lawyer with this bar registration number already exists.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var user = CreateUser(fullName, email, request.PhoneNumber);

            EnsureIdentitySucceeded(await userManager.CreateAsync(user, request.Password));
            EnsureIdentitySucceeded(await userManager.AddToRoleAsync(user, RoleNames.Lawyer));

            var profile = new LawyerProfile(
                user.Id,
                barRegistrationNumber,
                registrationLevel,
                timeProvider.GetUtcNow());

            dbContext.LawyerProfiles.Add(profile);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return CreateResponse(user, RoleNames.Lawyer, profile.ApprovalStatus);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            throw CreateUniqueConflict(exception);
        }
    }

    public async Task<TokenResponse> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeRequired(request.Email);
        var user = await userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive || await userManager.IsLockedOutAsync(user))
        {
            throw new AuthenticationFailedException();
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            throw new AuthenticationFailedException();
        }

        if (await userManager.GetAccessFailedCountAsync(user) > 0)
        {
            EnsureIdentitySucceeded(await userManager.ResetAccessFailedCountAsync(user));
        }

        return await IssueTokenPairAsync(
            user,
            ipAddress,
            userAgent,
            cancellationToken);
    }

    public async Task<TokenResponse> RefreshTokenAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var rawToken = NormalizeRequired(request.RefreshToken);
        var tokenHash = HashRefreshToken(rawToken);
        var now = timeProvider.GetUtcNow();
        var existingToken = await dbContext.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            throw new AuthenticationFailedException("Refresh token is invalid.");
        }

        if (existingToken.RevokedAt is not null)
        {
            await RevokeAllActiveTokensAsync(existingToken.UserId, ipAddress, now, cancellationToken);
            throw new AuthenticationFailedException("Refresh token is no longer valid.");
        }

        if (existingToken.ExpiresAt <= now)
        {
            throw new AuthenticationFailedException("Refresh token has expired.");
        }

        var user = await userManager.FindByIdAsync(existingToken.UserId.ToString());

        if (user is null || !user.IsActive)
        {
            throw new AuthenticationFailedException("Refresh token is invalid.");
        }

        var tokenContext = await CreateTokenContextAsync(user, cancellationToken);
        var newRawToken = GenerateRefreshToken();
        var newRefreshToken = CreateRefreshToken(
            user.Id,
            newRawToken,
            ipAddress,
            userAgent,
            now);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        dbContext.RefreshTokens.Add(newRefreshToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var updatedRows = await dbContext.RefreshTokens
            .Where(token => token.Id == existingToken.Id
                            && token.RevokedAt == null
                            && token.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAt, now)
                .SetProperty(token => token.RevokedByIp, NormalizeIpAddress(ipAddress))
                .SetProperty(token => token.ReplacedByTokenId, newRefreshToken.Id),
                cancellationToken);

        if (updatedRows != 1)
        {
            dbContext.RefreshTokens.Remove(newRefreshToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await RevokeAllActiveTokensAsync(user.Id, ipAddress, now, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            throw new AuthenticationFailedException("Refresh token is no longer valid.");
        }

        await transaction.CommitAsync(cancellationToken);

        return CreateTokenResponse(
            tokenContext,
            newRawToken,
            newRefreshToken.ExpiresAt);
    }

    public async Task RevokeRefreshTokenAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = HashRefreshToken(NormalizeRequired(request.RefreshToken));
        var now = timeProvider.GetUtcNow();

        await dbContext.RefreshTokens
            .Where(token => token.TokenHash == tokenHash && token.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAt, now)
                .SetProperty(token => token.RevokedByIp, NormalizeIpAddress(ipAddress)),
                cancellationToken);
    }

    public async Task RequestPasswordResetAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!passwordResetEmailSender.IsConfigured)
        {
            throw new ServiceUnavailableException(
                "Password recovery email delivery is temporarily unavailable.");
        }

        var email = NormalizeRequired(request.Email);
        var user = await userManager.FindByEmailAsync(email);

        // Always return the same API response to prevent account enumeration.
        if (user is null || !user.IsActive)
        {
            return;
        }

        var identityToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(identityToken));
        var resetLink = BuildResetLink(user.Email!, encodedToken);

        await passwordResetEmailSender.SendAsync(
            user.Email!,
            user.FullName,
            resetLink,
            cancellationToken);
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeRequired(request.Email);
        var user = await userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive)
        {
            throw new BadRequestException("The password reset request is invalid or has expired.");
        }

        string identityToken;
        try
        {
            identityToken = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(request.Token));
        }
        catch (FormatException)
        {
            throw new BadRequestException("The password reset request is invalid or has expired.");
        }

        var result = await userManager.ResetPasswordAsync(user, identityToken, request.NewPassword);
        if (!result.Succeeded)
        {
            ThrowPasswordResetFailure(result);
        }

        await RevokeAllActiveTokensAsync(
            user.Id,
            ipAddress,
            timeProvider.GetUtcNow(),
            cancellationToken);
    }

    private async Task<TokenResponse> IssueTokenPairAsync(
        ApplicationUser user,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        var tokenContext = await CreateTokenContextAsync(user, cancellationToken);
        var rawRefreshToken = GenerateRefreshToken();
        var refreshToken = CreateRefreshToken(
            user.Id,
            rawRefreshToken,
            ipAddress,
            userAgent,
            timeProvider.GetUtcNow());

        dbContext.RefreshTokens.Add(refreshToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreateTokenResponse(tokenContext, rawRefreshToken, refreshToken.ExpiresAt);
    }

    private async Task<TokenContext> CreateTokenContextAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        var approvalStatus = await dbContext.LawyerProfiles
            .Where(profile => profile.UserId == user.Id)
            .Select(profile => (LawyerApprovalStatus?)profile.ApprovalStatus)
            .SingleOrDefaultAsync(cancellationToken);
        var subject = new TokenSubject(
            user.Id,
            user.FullName,
            user.Email!,
            user.SecurityStamp!,
            roles,
            approvalStatus);

        return new TokenContext(
            tokenService.CreateAccessToken(subject),
            new AuthenticatedUserResponse(
                user.Id,
                user.FullName,
                user.Email!,
                roles,
                approvalStatus));
    }

    private TokenResponse CreateTokenResponse(
        TokenContext tokenContext,
        string rawRefreshToken,
        DateTimeOffset refreshTokenExpiresAt)
    {
        return new TokenResponse(
            tokenContext.AccessToken.Token,
            tokenContext.AccessToken.ExpiresAt,
            rawRefreshToken,
            refreshTokenExpiresAt,
            tokenContext.User);
    }

    private RefreshToken CreateRefreshToken(
        Guid userId,
        string rawToken,
        string? ipAddress,
        string? userAgent,
        DateTimeOffset createdAt)
    {
        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = HashRefreshToken(rawToken),
            CreatedAt = createdAt,
            ExpiresAt = createdAt.AddDays(_jwtOptions.RefreshTokenDays),
            CreatedByIp = NormalizeIpAddress(ipAddress),
            UserAgent = Truncate(userAgent, 512)
        };
    }

    private async Task RevokeAllActiveTokensAsync(
        Guid userId,
        string? ipAddress,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        await dbContext.RefreshTokens
            .Where(token => token.UserId == userId
                            && token.RevokedAt == null
                            && token.ExpiresAt > revokedAt)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAt, revokedAt)
                .SetProperty(token => token.RevokedByIp, NormalizeIpAddress(ipAddress)),
                cancellationToken);
    }

    private async Task EnsureEmailIsAvailableAsync(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = userManager.NormalizeEmail(email);

        if (await dbContext.Users.AnyAsync(
                user => user.NormalizedEmail == normalizedEmail,
                cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }
    }

    private string BuildResetLink(string email, string token)
    {
        var separator = _passwordResetOptions.FrontendUrl.Contains('?', StringComparison.Ordinal)
            ? '&'
            : '?';

        return $"{_passwordResetOptions.FrontendUrl}{separator}email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }

    private static void ThrowPasswordResetFailure(IdentityResult result)
    {
        if (result.Errors.Any(error =>
                error.Code.Equals("InvalidToken", StringComparison.OrdinalIgnoreCase)))
        {
            throw new BadRequestException("The password reset request is invalid or has expired.");
        }

        var passwordErrors = result.Errors
            .Select(error => error.Description)
            .Distinct()
            .ToArray();

        throw new RequestValidationException(
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["newPassword"] = passwordErrors
            });
    }

    private ApplicationUser CreateUser(
        string fullName,
        string email,
        string? phoneNumber)
    {
        return new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            UserName = email,
            PhoneNumber = NormalizeOptional(phoneNumber),
            CreatedAt = timeProvider.GetUtcNow(),
            IsActive = true,
            LockoutEnabled = true
        };
    }

    private static RegistrationResponse CreateResponse(
        ApplicationUser user,
        string role,
        LawyerApprovalStatus? approvalStatus)
    {
        return new RegistrationResponse(
            user.Id,
            user.FullName,
            user.Email!,
            user.PhoneNumber,
            role,
            approvalStatus);
    }

    private static void EnsureIdentitySucceeded(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = result.Errors
            .GroupBy(error => GetValidationField(error.Code), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).Distinct().ToArray(),
                StringComparer.OrdinalIgnoreCase);

        throw new RequestValidationException(errors);
    }

    private static string GetValidationField(string identityErrorCode)
    {
        if (identityErrorCode.Contains("Password", StringComparison.OrdinalIgnoreCase))
        {
            return "password";
        }

        if (identityErrorCode.Contains("Email", StringComparison.OrdinalIgnoreCase)
            || identityErrorCode.Contains("UserName", StringComparison.OrdinalIgnoreCase))
        {
            return "email";
        }

        return "registration";
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        };
    }

    private static ConflictException CreateUniqueConflict(DbUpdateException exception)
    {
        var postgresException = (PostgresException)exception.InnerException!;

        return postgresException.ConstraintName switch
        {
            "IX_LawyerProfiles_BarRegistrationNumber" => new ConflictException(
                "A lawyer with this bar registration number already exists."),
            _ => new ConflictException("An account with this email already exists.")
        };
    }

    private static string NormalizeRequired(string value)
    {
        return value.Trim();
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string GenerateRefreshToken()
    {
        return Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(
            RandomNumberGenerator.GetBytes(64));
    }

    private static string HashRefreshToken(string rawToken)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
    }

    private static string? NormalizeIpAddress(string? ipAddress)
    {
        return Truncate(NormalizeOptional(ipAddress), 45);
    }

    private static string? Truncate(string? value, int maximumLength)
    {
        var normalized = NormalizeOptional(value);

        return normalized is null || normalized.Length <= maximumLength
            ? normalized
            : normalized[..maximumLength];
    }

    private sealed record TokenContext(
        AccessTokenResult AccessToken,
        AuthenticatedUserResponse User);
}
