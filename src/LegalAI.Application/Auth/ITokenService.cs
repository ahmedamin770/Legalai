using LegalAI.Application.Auth.Models;

namespace LegalAI.Application.Auth;

public interface ITokenService
{
    AccessTokenResult CreateAccessToken(TokenSubject subject);
}
