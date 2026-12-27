using System.Net;

namespace DDD.Core.ApplicationServices.Exceptions;

public class ApplicationUnauthorizedException : ApplicationServiceException
{
    public ApplicationUnauthorizedException(string message, Exception? innerException = null)
        : base(message, HttpStatusCode.Unauthorized, innerException) { }
}
