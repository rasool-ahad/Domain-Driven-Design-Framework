using System.Net;

namespace DDD.Core.ApplicationServices.Exceptions;

public class ApplicationBadRequestException : ApplicationServiceException
{
    public ApplicationBadRequestException(string message, Exception? innerException = null)
        : base(message, HttpStatusCode.BadRequest, innerException) { }
}
