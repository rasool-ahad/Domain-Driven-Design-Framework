using System.Net;

namespace DDD.Core.ApplicationServices.Exceptions;

public class ApplicationNotFoundException : ApplicationServiceException
{
    public ApplicationNotFoundException(string message, Exception? innerException = null)
        : base(message, HttpStatusCode.NotFound, innerException) { }
}
