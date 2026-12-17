using System.Net;
using System.Security.Cryptography;
using System.Text;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;

namespace SportConnect.Application.Services.Auth;

internal static class AuthUserGuard
{
    public static void EnsureActive(User user, HttpStatusCode statusCode = HttpStatusCode.Forbidden)
    {
        if (user.Status)
        {
            return;
        }

        if (statusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedException("Tài khoản của bạn đã bị khóa.", ErrorCodes.AuthAccountLocked);
        }

        if (statusCode == HttpStatusCode.Forbidden)
        {
            throw new ForbiddenException("Tài khoản của bạn đã bị khóa.", ErrorCodes.AuthAccountLocked);
        }

        throw new AppException("Tài khoản của bạn đã bị khóa.", statusCode, ErrorCodes.AuthAccountLocked);
    }

    public static bool FixedTimeEquals(string? left, string? right)
    {
        if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(left)),
            SHA256.HashData(Encoding.UTF8.GetBytes(right)));
    }

    public static string RequireValidJwtSecret(JwtSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.SecretKey) ||
            settings.SecretKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Missing or placeholder JwtSettings:SecretKey configuration.");
        }

        return settings.SecretKey;
    }
}
