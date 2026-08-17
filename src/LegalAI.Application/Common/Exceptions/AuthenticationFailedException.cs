namespace LegalAI.Application.Common.Exceptions;

public sealed class AuthenticationFailedException(
    string message = "Invalid authentication credentials.") : Exception(message);
