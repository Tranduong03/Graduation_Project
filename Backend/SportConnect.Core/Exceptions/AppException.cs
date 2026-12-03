using System.Net;

namespace SportConnect.Core.Exceptions;

public class AppException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string? ErrorCode { get; }
    public object?[] MessageArgs { get; }

    public AppException(
        string message,
        HttpStatusCode statusCode = HttpStatusCode.BadRequest,
        string? errorCode = null,
        params object?[] messageArgs)
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        MessageArgs = messageArgs ?? [];
    }
}
