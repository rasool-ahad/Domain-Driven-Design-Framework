using System.Net;

namespace DDD.Core.ApplicationServices.Exceptions;

public class ApplicationConflictException : ApplicationServiceException
{
    public ApplicationConflictException(string message, Exception? innerException = null)
        : base(message, HttpStatusCode.Conflict, innerException) { }
}
