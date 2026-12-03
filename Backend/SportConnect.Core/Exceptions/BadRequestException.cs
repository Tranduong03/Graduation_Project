using System.Net;

namespace SportConnect.Core.Exceptions;

public class BadRequestException : AppException
{
    public BadRequestException(string message, string? errorCode = null, params object?[] messageArgs)
        : base(message, HttpStatusCode.BadRequest, errorCode, messageArgs)
    {
    }
}
