using System.Net;

namespace DDD.Core.ApplicationServices.Exceptions;

public class ApplicationForbiddenException : ApplicationServiceException
{
    public ApplicationForbiddenException(string message, Exception? innerException = null)
        : base(message, HttpStatusCode.Forbidden, innerException) { }
}
