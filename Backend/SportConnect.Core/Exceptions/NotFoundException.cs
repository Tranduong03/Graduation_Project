using System.Net;

namespace SportConnect.Core.Exceptions;

public class NotFoundException : AppException
{
    public NotFoundException(string message, string? errorCode = null, params object?[] messageArgs)
        : base(message, HttpStatusCode.NotFound, errorCode, messageArgs)
    {
    }
}
