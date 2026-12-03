using System.Net;

namespace SportConnect.Core.Exceptions;

public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message, string? errorCode = null, params object?[] messageArgs)
        : base(message, HttpStatusCode.Unauthorized, errorCode, messageArgs)
    {
    }
}
