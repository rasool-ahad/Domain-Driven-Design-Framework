using System.Net;

namespace DDD.Core.ApplicationServices.Exceptions;

public class ApplicationServiceException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public ApplicationServiceException(string message, HttpStatusCode statusCode, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}
