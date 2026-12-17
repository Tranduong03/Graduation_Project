using System.Security.Claims;
using SportConnect.Core.Entities;

namespace SportConnect.Application.Interfaces.Services;

public interface IJwtTokenService
{
    Task<string> GenerateAccessTokenAsync(User user);
    string GenerateRefreshToken();
    ClaimsPrincipal GetPrincipalFromExpiredToken(string token);
}
