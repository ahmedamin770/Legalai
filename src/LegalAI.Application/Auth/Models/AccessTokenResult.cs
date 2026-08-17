namespace LegalAI.Application.Auth.Models;

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAt);
