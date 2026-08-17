using LegalAI.Application.Auth.DTOs;

namespace LegalAI.Application.Auth;

public interface IAccountService
{
    Task<CurrentUserResponse> GetCurrentUserAsync(
        CancellationToken cancellationToken = default);
}
