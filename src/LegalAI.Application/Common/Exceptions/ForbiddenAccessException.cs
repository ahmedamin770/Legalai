namespace LegalAI.Application.Common.Exceptions;

public sealed class ForbiddenAccessException(string message = "Access to this resource is forbidden.")
    : Exception(message);
