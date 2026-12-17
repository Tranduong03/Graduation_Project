using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Services.Auth;

namespace SportConnect.UnitTests.Wave2;

public class JwtTokenServiceTests
{
    private const string Secret = "ThisIsAVeryLongSecretKeyForJwtTokenServiceTests1234567890ABCDEFGHI!";

    private static IOptions<JwtSettings> BuildJwtOptions(string secret = Secret) =>
        Options.Create(new JwtSettings
        {
            SecretKey = secret,
            Issuer = "SportConnect.API",
            Audience = "SportConnect.App",
            ExpiryMinutes = 15,
            RefreshTokenExpiryDays = 7
        });

    [Fact]
    public async Task GenerateAccessTokenAsync_IncludesAllClaimsAndBatchLoadedRoles()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var role1 = new Role { RoleName = AppRoles.Default };
        var role2 = new Role { RoleName = AppRoles.Owner };
        var user = new User
        {
            Id = userId,
            Username = "alice",
            Email = "alice@test.com",
            FullName = "Alice Nguyen",
            AvatarUrl = "/icon/a.png",
            Phone = "0901234567"
        };
        db.Roles.AddRange(role1, role2);
        db.Users.Add(user);
        db.UserRoles.AddRange(
            new UserRole { UserId = userId, RoleId = role1.Id },
            new UserRole { UserId = userId, RoleId = role2.Id });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new JwtTokenService(uow, BuildJwtOptions());

        var tokenString = await service.GenerateAccessTokenAsync(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

        jwt.Issuer.Should().Be("SportConnect.API");
        jwt.Audiences.Should().Contain("SportConnect.App");
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == userId.ToString());
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "alice@test.com");
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.UniqueName && c.Value == "alice");
        jwt.Claims.Should().Contain(c => c.Type == "FullName" && c.Value == "Alice Nguyen");
        jwt.Claims.Should().Contain(c => c.Type == "AvatarUrl" && c.Value == "/icon/a.png");
        jwt.Claims.Should().Contain(c => c.Type == "Phone" && c.Value == "0901234567");
        jwt.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value)
            .Should().BeEquivalentTo(new[] { AppRoles.Default, AppRoles.Owner });
    }

    [Fact]
    public async Task GenerateAccessTokenAsync_HandlesZeroRolesNullableFieldsAndInvalidConfigGuards()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var user = new User { Id = Guid.NewGuid(), Username = "norole", Email = "no@test.com", FullName = null, AvatarUrl = null, Phone = null };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new JwtTokenService(uow, BuildJwtOptions());
        var token = await service.GenerateAccessTokenAsync(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        jwt.Claims.Where(c => c.Type == ClaimTypes.Role).Should().BeEmpty();

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.GenerateAccessTokenAsync(null!));

        var badService1 = new JwtTokenService(Mock.Of<IUnitOfWork>(), BuildJwtOptions(""));
        var badService2 = new JwtTokenService(Mock.Of<IUnitOfWork>(), BuildJwtOptions("YOUR_JWT_SECRET_KEY"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => badService1.GenerateAccessTokenAsync(user));
        await Assert.ThrowsAsync<InvalidOperationException>(() => badService2.GenerateAccessTokenAsync(user));
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsUniqueBase64Tokens_And_GetPrincipalAcceptsExpiredHs256Only()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);
        var service = new JwtTokenService(uow, BuildJwtOptions());

        var rt1 = service.GenerateRefreshToken();
        var rt2 = service.GenerateRefreshToken();
        rt1.Should().NotBeNullOrWhiteSpace();
        rt1.Should().NotBe(rt2);
        Convert.FromBase64String(rt1).Should().HaveCount(32);

        // Expired HS256 token succeeds
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret));
        var userId = Guid.NewGuid();
        var expiredToken = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: "SportConnect.API",
            audience: "SportConnect.App",
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()) },
            notBefore: DateTime.UtcNow.AddHours(-2),
            expires: DateTime.UtcNow.AddHours(-1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));

        var principal = service.GetPrincipalFromExpiredToken(expiredToken);
        principal.FindFirst(ClaimTypes.NameIdentifier)?.Value.Should().Be(userId.ToString());

        // HS512, wrong issuer, and blank tokens rejected
        var nonHs256Token = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: "SportConnect.API",
            audience: "SportConnect.App",
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()) },
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha512)));

        var wrongIssuerToken = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: "Other.Issuer",
            audience: "SportConnect.App",
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()) },
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));

        Assert.ThrowsAny<SecurityTokenException>(() => service.GetPrincipalFromExpiredToken(nonHs256Token));
        Assert.ThrowsAny<SecurityTokenException>(() => service.GetPrincipalFromExpiredToken(wrongIssuerToken));
        Assert.ThrowsAny<SecurityTokenException>(() => service.GetPrincipalFromExpiredToken("not-a-jwt"));
        Assert.ThrowsAny<SecurityTokenException>(() => service.GetPrincipalFromExpiredToken(" "));
        Assert.ThrowsAny<SecurityTokenException>(() => service.GetPrincipalFromExpiredToken(null!));
    }
}
