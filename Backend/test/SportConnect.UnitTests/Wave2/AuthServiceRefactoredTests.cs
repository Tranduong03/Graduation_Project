using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Auth;

namespace SportConnect.UnitTests.Wave2;

public class AuthServiceRefactoredTests
{
    private const string Secret = "ThisIsAVeryLongSecretKeyForSportConnectUnitTests1234567890ABCDEFGHI!";

    private static IOptions<JwtSettings> BuildJwtOptions() =>
        Options.Create(new JwtSettings
        {
            SecretKey = Secret,
            Issuer = "SportConnect.API",
            Audience = "SportConnect.App",
            ExpiryMinutes = 15,
            RefreshTokenExpiryDays = 7
        });

    private static IOptions<AdminSettings> BuildAdminOptions() =>
        Options.Create(new AdminSettings { SecretKey = "ADMIN_SECRET" });

    private static string BuildExpiredJwt(Guid userId)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: "SportConnect.API",
            audience: "SportConnect.App",
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()) },
            notBefore: DateTime.UtcNow.AddHours(-2),
            expires: DateTime.UtcNow.AddHours(-1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }

    [Fact]
    public async Task ExternalLoginAsync_UsesProviderApplyIdentity_ProtectsGoogleIdFromOtherProviders_AndChecksLocked()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateAccessTokenAsync(It.IsAny<User>())).ReturnsAsync("jwt-token");
        jwtMock.Setup(j => j.GenerateRefreshToken()).Returns("refresh-token");

        var googleProviderMock = new Mock<IExternalAuthProvider>();
        googleProviderMock.SetupGet(p => p.ProviderName).Returns("Google");
        googleProviderMock.Setup(p => p.VerifyTokenAsync("tok-new"))
            .ReturnsAsync(new ExternalUserInfo("sub-1", "newuser@gmail.com", "New User", "https://pic/1.png"));
        googleProviderMock.Setup(p => p.VerifyTokenAsync("tok-existing"))
            .ReturnsAsync(new ExternalUserInfo("sub-2", "existing@gmail.com", "Existing", "https://pic/2.png"));
        googleProviderMock.Setup(p => p.VerifyTokenAsync("tok-already-linked"))
            .ReturnsAsync(new ExternalUserInfo("sub-new", "linked@gmail.com", "Linked", ""));
        googleProviderMock.Setup(p => p.VerifyTokenAsync("tok-locked"))
            .ReturnsAsync(new ExternalUserInfo("sub-locked", "locked@gmail.com", "Locked", ""));
        googleProviderMock.Setup(p => p.ApplyExternalIdentity(It.IsAny<User>(), It.IsAny<ExternalUserInfo>()))
            .Callback<User, ExternalUserInfo>((u, info) =>
            {
                if (string.IsNullOrEmpty(u.GoogleId)) u.GoogleId = info.ProviderKey;
            });

        var facebookProviderMock = new Mock<IExternalAuthProvider>();
        facebookProviderMock.SetupGet(p => p.ProviderName).Returns("Facebook");
        facebookProviderMock.Setup(p => p.VerifyTokenAsync("fb-tok"))
            .ReturnsAsync(new ExternalUserInfo("fb-777", "fbuser@facebook.com", "FB User", ""));

        db.Users.AddRange(
            new User { Username = "existing", Email = "existing@gmail.com", GoogleId = null, Status = true },
            new User { Username = "linked", Email = "linked@gmail.com", GoogleId = "orig-sub", Status = true },
            new User { Username = "locked", Email = "locked@gmail.com", GoogleId = null, Status = false });
        await db.SaveChangesAsync();

        var service = new AuthService(
            uow,
            BuildJwtOptions(),
            BuildAdminOptions(),
            jwtMock.Object,
            Mock.Of<IPasswordResetService>(),
            new[] { googleProviderMock.Object, facebookProviderMock.Object });

        // 1. New Google user gets created + Default role + GoogleId via ApplyExternalIdentity
        var res1 = await service.GoogleLoginAsync(new GoogleLoginDto { Token = "tok-new" });
        res1.Token.Should().Be("jwt-token");
        var createdUser = await db.Users.FirstAsync(u => u.Email == "newuser@gmail.com");
        createdUser.GoogleId.Should().Be("sub-1");
        (await db.UserRoles.Include(ur => ur.Role)
            .AnyAsync(ur => ur.UserId == createdUser.Id && ur.Role.RoleName == AppRoles.Default)).Should().BeTrue();

        // 2. Existing user without GoogleId gets linked
        await service.ExternalLoginAsync("google", "tok-existing");
        (await db.Users.FirstAsync(u => u.Email == "existing@gmail.com")).GoogleId.Should().Be("sub-2");

        // 3. Existing user with GoogleId stays intact
        await service.ExternalLoginAsync("Google", "tok-already-linked");
        (await db.Users.FirstAsync(u => u.Email == "linked@gmail.com")).GoogleId.Should().Be("orig-sub");

        // 4. Non-Google provider (Facebook) must NOT pollute User.GoogleId
        await service.ExternalLoginAsync("Facebook", "fb-tok");
        var fbUser = await db.Users.FirstAsync(u => u.Email == "fbuser@facebook.com");
        fbUser.GoogleId.Should().BeNull();
        facebookProviderMock.Verify(p => p.ApplyExternalIdentity(It.IsAny<User>(), It.Is<ExternalUserInfo>(i => i.ProviderKey == "fb-777")), Times.Once);

        // 5. Locked external user throws ForbiddenException
        await Assert.ThrowsAsync<ForbiddenException>(() => service.ExternalLoginAsync("Google", "tok-locked"));

        // 6. Blank/unsupported provider
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ExternalLoginAsync("Twitter", "t"))).ErrorCode.Should().Be(ErrorCodes.AuthUnsupportedExternalProvider);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ExternalLoginAsync(" ", "t"))).ErrorCode.Should().Be(ErrorCodes.AuthUnsupportedExternalProvider);
    }

    [Fact]
    public async Task RefreshAsync_RejectsNullTokenAfterRevocation_AndMapsBadJwtWithoutHttp500()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var user = new User
        {
            Username = "revoked",
            Email = "revoked@test.com",
            RefreshToken = null,
            RefreshTokenExpiry = null,
            Status = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var jwtOptions = BuildJwtOptions();
        var jwtService = new JwtTokenService(uow, jwtOptions);
        var service = new AuthService(
            uow,
            jwtOptions,
            BuildAdminOptions(),
            jwtService,
            new PasswordResetService(uow, Mock.Of<IEmailService>(), jwtOptions),
            Array.Empty<IExternalAuthProvider>());

        var expiredJwt = BuildExpiredJwt(user.Id);

        // Null/empty refresh token must NEVER match revoked RefreshToken == null (Critical security fix)
        (await Assert.ThrowsAsync<UnauthorizedException>(() => service.RefreshAsync(new RefreshTokenDto
        {
            AccessToken = expiredJwt,
            RefreshToken = null!
        }))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidRefreshToken);

        (await Assert.ThrowsAsync<UnauthorizedException>(() => service.RefreshAsync(new RefreshTokenDto
        {
            AccessToken = expiredJwt,
            RefreshToken = ""
        }))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidRefreshToken);

        // Malformed / null DTO / invalid JWT maps to BadRequestException (400), NOT 500 SecurityTokenException
        (await Assert.ThrowsAsync<BadRequestException>(() => service.RefreshAsync(null!))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidToken);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.RefreshAsync(new RefreshTokenDto { AccessToken = "not-a-jwt", RefreshToken = "rt" }))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidToken);
    }

    [Fact]
    public async Task Login_Register_ChangePassword_And_RefreshToken_CoverRemainingBranchesAndNullGuards()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var googleUser = new User { Username = "guser", Email = "g@test.com", PasswordHash = null, Status = true };
        var normalUser = new User { Username = "nuser", Email = "n@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("OldPass123!"), Status = true };
        var lockedUser = new User { Username = "luser", Email = "l@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass123!"), Status = false };
        db.Users.AddRange(googleUser, normalUser, lockedUser);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var jwtOptions = BuildJwtOptions();
        var service = new AuthService(
            uow,
            jwtOptions,
            BuildAdminOptions(),
            new JwtTokenService(uow, jwtOptions),
            Mock.Of<IPasswordResetService>(),
            Array.Empty<IExternalAuthProvider>());

        // Google-only user logging in via password -> AuthGoogleLoginRequired
        (await Assert.ThrowsAsync<BadRequestException>(() => service.LoginAsync(new LoginDto { UsernameOrEmail = "guser", Password = "123" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthGoogleLoginRequired);

        // Null LoginDto / missing inputs -> AuthInvalidCredentials (not 500)
        (await Assert.ThrowsAsync<BadRequestException>(() => service.LoginAsync(null!))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidCredentials);

        // Register guards
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.RegisterAsync(null!));
        (await Assert.ThrowsAsync<BadRequestException>(() => service.RegisterAsync(new RegisterDto { Username = "x", Password = "Password123!" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthProvideEmailOrPhone);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.RegisterAsync(new RegisterDto { Username = "nuser", Email = "new@test.com", Password = "Password123!" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthDuplicateAccount);

        // ChangePassword guards & flows
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.ChangePasswordAsync(normalUser.Id, null!));
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ChangePasswordAsync(Guid.NewGuid(), new ChangePasswordDto { NewPassword = "NewPassword1!" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthUserNotFound);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ChangePasswordAsync(normalUser.Id, new ChangePasswordDto { OldPassword = "Wrong", NewPassword = "NewPassword1!" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthIncorrectOldPassword);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ChangePasswordAsync(normalUser.Id, new ChangePasswordDto { OldPassword = "OldPass123!", NewPassword = "123" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthPasswordMinLength);
        (await service.ChangePasswordAsync(googleUser.Id, new ChangePasswordDto { OldPassword = null, NewPassword = "SetPassword1!" })).Should().BeTrue();
        BCrypt.Net.BCrypt.Verify("SetPassword1!", googleUser.PasswordHash).Should().BeTrue();

        // RefreshTokenAsync branches
        (await Assert.ThrowsAsync<BadRequestException>(() => service.RefreshTokenAsync(Guid.NewGuid()))).ErrorCode.Should().Be(ErrorCodes.AuthUserNotFound);
        await Assert.ThrowsAsync<UnauthorizedException>(() => service.RefreshTokenAsync(lockedUser.Id));
        var refreshedJwt = await service.RefreshTokenAsync(normalUser.Id);
        refreshedJwt.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void DIContainer_ResolvesAuthServiceWithHttpClientFactoryGoogleProviderAndCollaborators()
    {
        var services = new ServiceCollection();
        services.AddDbContext<MyDbContext>(opt => opt.UseInMemoryDatabase(Guid.NewGuid().ToString("N")));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.Configure<JwtSettings>(opt =>
        {
            opt.SecretKey = Secret;
            opt.Issuer = "SportConnect.API";
            opt.Audience = "SportConnect.App";
            opt.ExpiryMinutes = 15;
            opt.RefreshTokenExpiryDays = 7;
        });
        services.Configure<AdminSettings>(opt => opt.SecretKey = "ADMIN_SECRET");
        services.AddScoped(_ => Mock.Of<IEmailService>());
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddHttpClient<IExternalAuthProvider, GoogleAuthProvider>(c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddScoped<IAuthService, AuthService>();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IAuthService>().Should().BeOfType<AuthService>();
        scope.ServiceProvider.GetRequiredService<IJwtTokenService>().Should().BeOfType<JwtTokenService>();
        scope.ServiceProvider.GetRequiredService<IPasswordResetService>().Should().BeOfType<PasswordResetService>();
        scope.ServiceProvider.GetServices<IExternalAuthProvider>().Should().ContainSingle(p => p is GoogleAuthProvider);
    }
}
