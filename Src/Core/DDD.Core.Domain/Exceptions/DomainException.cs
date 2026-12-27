namespace DDD.Core.Domain.Exceptions;

public class DomainException : DomainStateException
{
    public DomainException(string message, params string[] parameters)
        : base(message, parameters) { }
}
