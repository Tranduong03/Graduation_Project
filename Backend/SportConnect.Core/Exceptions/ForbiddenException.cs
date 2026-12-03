using System.Net;

namespace SportConnect.Core.Exceptions;

public class ForbiddenException : AppException
{
    public ForbiddenException(string message, string? errorCode = null, params object?[] messageArgs)
        : base(message, HttpStatusCode.Forbidden, errorCode, messageArgs)
    {
    }
}
