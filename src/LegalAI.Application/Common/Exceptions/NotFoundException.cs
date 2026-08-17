namespace LegalAI.Application.Common.Exceptions;

public sealed class NotFoundException(string message) : Exception(message)
{
    public static NotFoundException For<T>(object key)
    {
        return new NotFoundException($"{typeof(T).Name} with identifier '{key}' was not found.");
    }
}
