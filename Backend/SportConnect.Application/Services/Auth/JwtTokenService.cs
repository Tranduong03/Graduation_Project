using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SportConnect.Application.Options;
using SportConnect.Core.Entities;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Auth;

public class JwtTokenService : IJwtTokenService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly JwtSettings _jwtSettings;

    public JwtTokenService(IUnitOfWork unitOfWork, IOptions<JwtSettings> jwtOptions)
    {
        _unitOfWork = unitOfWork;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<string> GenerateAccessTokenAsync(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var secretKey = AuthUserGuard.RequireValidJwtSecret(_jwtSettings);
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.UniqueName, user.Username ?? string.Empty),
            new("FullName", user.FullName ?? string.Empty),
            new("AvatarUrl", user.AvatarUrl ?? string.Empty),
            new("Phone", user.Phone ?? string.Empty)
        };

        // Load all user roles in two queries to avoid N+1 roundtrips
        var userRoles = (await _unitOfWork.Repository<UserRole>().FindAsync(ur => ur.UserId == user.Id)).ToList();
        if (userRoles.Count > 0)
        {
            var roleIds = userRoles.Select(ur => ur.RoleId).ToHashSet();
            var roles = await _unitOfWork.Repository<Role>().FindAsync(r => roleIds.Contains(r.Id));
            var rolesById = roles.ToDictionary(r => r.Id);
            foreach (var userRole in userRoles)
            {
                if (rolesById.TryGetValue(userRole.RoleId, out var role))
                {
                    claims.Add(new Claim(ClaimTypes.Role, role.RoleName));
                }
            }
        }

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        RandomNumberGenerator.Fill(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    public ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new SecurityTokenException("Token không hợp lệ.");
        }

        var secretKey = AuthUserGuard.RequireValidJwtSecret(_jwtSettings);
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = true,
            ValidateIssuer = true,
            ValidIssuer = _jwtSettings.Issuer,
            ValidAudience = _jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ValidateLifetime = false // Cho phép token đã hết hạn khi silent refresh
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        ClaimsPrincipal principal;
        SecurityToken securityToken;
        try
        {
            principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out securityToken);
        }
        catch (ArgumentException ex)
        {
            // Microsoft.IdentityModel 8.x ném SecurityTokenMalformedException (: ArgumentException) khi chuỗi không phải JWT 3/5 đoạn
            throw new SecurityTokenException("Token không hợp lệ.", ex);
        }

        if (securityToken is not JwtSecurityToken jwtSecurityToken ||
            !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
        {
            throw new SecurityTokenException("Token không hợp lệ.");
        }

        return principal;
    }
}
