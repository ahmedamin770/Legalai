using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LegalAI.Application.Auth;
using LegalAI.Application.Auth.Models;
using LegalAI.Application.Common.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LegalAI.Infrastructure.Identity;

public sealed class JwtTokenService(
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider) : ITokenService
{
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public AccessTokenResult CreateAccessToken(TokenSubject subject)
    {
        var issuedAt = timeProvider.GetUtcNow();
        var expiresAt = issuedAt.AddMinutes(_jwtOptions.AccessTokenMinutes);
        var claims = CreateClaims(subject);
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new AccessTokenResult(
            new JwtSecurityTokenHandler().WriteToken(token),
            expiresAt);
    }

    private static IEnumerable<Claim> CreateClaims(TokenSubject subject)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, subject.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Email, subject.Email),
            new(ClaimTypes.NameIdentifier, subject.UserId.ToString()),
            new(ClaimTypes.Name, subject.FullName),
            new(CustomClaimTypes.SecurityStamp, subject.SecurityStamp)
        };

        claims.AddRange(subject.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        if (subject.LawyerApprovalStatus is not null)
        {
            claims.Add(new Claim(
                CustomClaimTypes.LawyerStatus,
                subject.LawyerApprovalStatus.Value.ToString()));
        }

        return claims;
    }
}
