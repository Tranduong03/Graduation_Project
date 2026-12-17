using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using SportConnect.API.Controllers;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Services.Auth;

namespace SportConnect.UnitTests.Characterization;

public class AuthServiceTests
{
    private const string TestSecret = "ThisIsAVeryLongSecretKeyForSportConnectUnitTests12345!";

    private static IOptions<JwtSettings> BuildJwtOptions() =>
        Options.Create(new JwtSettings
        {
            SecretKey = TestSecret,
            Issuer = "SportConnect.Test",
            Audience = "SportConnect.Client",
            ExpiryMinutes = 60,
            RefreshTokenExpiryDays = 7
        });

    private static IOptions<AdminSettings> BuildAdminOptions() =>
        Options.Create(new AdminSettings
        {
            SecretKey = "SUPER_SECRET_ADMIN_KEY"
        });

    private static AuthService CreateAuthService(IUnitOfWork uow, IEmailService? emailService = null)
    {
        var jwtOptions = BuildJwtOptions();
        return new AuthService(
            uow,
            jwtOptions,
            BuildAdminOptions(),
            new JwtTokenService(uow, jwtOptions),
            new PasswordResetService(uow, emailService ?? Mock.Of<IEmailService>(), jwtOptions),
            Array.Empty<IExternalAuthProvider>());
    }

    private static string BuildExpiredJwt(Guid userId)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "SportConnect.Test",
            audience: "SportConnect.Client",
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()) },
            notBefore: DateTime.UtcNow.AddHours(-2),
            expires: DateTime.UtcNow.AddHours(-1),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task RegisterAndLogin_ProducesJwtWithExpectedClaimsAndRoles()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);
        var emailMock = new Mock<IEmailService>();
        var authService = CreateAuthService(uow, emailMock.Object);

        var regResult = await authService.RegisterAsync(new RegisterDto
        {
            Username = "alice",
            Email = "alice@test.com",
            Password = "Password123!",
            FullName = "Alice Nguyen",
            Phone = "0901234567"
        });

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(regResult.Token);
        var createdUser = db.Users.Single(u => u.Username == "alice");

        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == createdUser.Id.ToString());
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.UniqueName && c.Value == "alice");
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "alice@test.com");
        jwt.Claims.Should().Contain(c => c.Type == "FullName" && c.Value == "Alice Nguyen");
        jwt.Claims.Should().Contain(c => c.Type == "AvatarUrl" && !string.IsNullOrEmpty(c.Value));
        jwt.Claims.Should().Contain(c => c.Type == "Phone" && c.Value == "0901234567");
        jwt.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == AppRoles.Default);

        var loginResult = await authService.LoginAsync(new LoginDto
        {
            UsernameOrEmail = "alice@test.com",
            Password = "Password123!"
        });
        loginResult.Token.Should().NotBeNullOrWhiteSpace();
        loginResult.RefreshToken.Should().NotBe(regResult.RefreshToken);
    }

    [Fact]
    public async Task LoginAsync_RejectsWrongPasswordAndLockedAccount()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        db.Users.AddRange(
            new User
            {
                Username = "active",
                Email = "active@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("RightPass!"),
                Status = true
            },
            new User
            {
                Username = "locked",
                Email = "locked@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("RightPass!"),
                Status = false
            });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var authService = CreateAuthService(uow);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            authService.LoginAsync(new LoginDto { UsernameOrEmail = "active", Password = "Wrong" }));

        Func<Task> lockedCall = () => authService.LoginAsync(new LoginDto { UsernameOrEmail = "locked", Password = "RightPass!" });
        var ex = await lockedCall.Should().ThrowAsync<AppException>();
        ex.Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminLogin_RejectsNonAdminUser_AndAllowsAdminUser()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var defaultRole = new Role { RoleName = AppRoles.Default };
        var adminRole = new Role { RoleName = AppRoles.Admin };
        var normalUser = new User { Username = "normal", Email = "normal@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass123!"), Status = true };
        var adminUser = new User { Username = "superadmin", Email = "admin@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass123!"), Status = true };

        db.Roles.AddRange(defaultRole, adminRole);
        db.Users.AddRange(normalUser, adminUser);
        db.UserRoles.Add(new UserRole { UserId = normalUser.Id, RoleId = defaultRole.Id });
        db.UserRoles.Add(new UserRole { UserId = adminUser.Id, RoleId = adminRole.Id });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var authService = CreateAuthService(uow);

        Func<Task> nonAdminCall = () => authService.AdminLoginAsync(new AdminLoginDto
        {
            Username = "normal",
            Password = "Pass123!",
            AdminKey = "SUPER_SECRET_ADMIN_KEY"
        });
        await nonAdminCall.Should().ThrowAsync<BadRequestException>()
            .WithMessage("Bạn không có quyền truy cập trang quản trị.");

        var adminResult = await authService.AdminLoginAsync(new AdminLoginDto
        {
            Username = "superadmin",
            Password = "Pass123!",
            AdminKey = "SUPER_SECRET_ADMIN_KEY"
        });
        adminResult.Token.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task AuthService_And_Controller_RejectInvalidAdminKeyWith401()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);
        var authService = CreateAuthService(uow);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => authService.AdminLoginAsync(new AdminLoginDto
        {
            Username = "admin",
            Password = "123",
            AdminKey = "WRONG_KEY"
        }));
        ex.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var controller = new AuthController(authService);
        await Assert.ThrowsAsync<UnauthorizedException>(() => controller.AdminLogin(new AdminLoginDto
        {
            Username = "admin",
            Password = "123",
            AdminKey = "WRONG_KEY"
        }));
    }

    [Fact]
    public async Task ForgotAndResetPassword_SendsOtp_RollsBackOnEmailFailure_AndValidatesOtp()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var user = new User
        {
            Username = "bob",
            Email = "bob@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("OldPass123!"),
            RefreshToken = "old-refresh-token",
            RefreshTokenExpiry = DateTime.UtcNow.AddDays(5),
            Status = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var emailMock = new Mock<IEmailService>();
        emailMock.SetupSequence(e => e.SendEmailAsync("bob@test.com", It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("SMTP down"))
            .Returns(Task.CompletedTask);

        using var uow = new UnitOfWork(db);
        var authService = CreateAuthService(uow, emailMock.Object);

        // 1. SMTP throws -> must roll back PasswordResetTokenHash
        Func<Task> failSend = () => authService.ForgotPasswordAsync(new ForgotPasswordDto { Email = "bob@test.com" });
        await failSend.Should().ThrowAsync<InvalidOperationException>();
        user.PasswordResetTokenHash.Should().BeNull();
        user.PasswordResetTokenExpiry.Should().BeNull();

        // 2. Capture valid OTP on second attempt
        string? capturedBody = null;
        emailMock.Setup(e => e.SendEmailAsync("bob@test.com", It.IsAny<string>(), It.IsAny<string>()))
            .Callback<string, string, string>((_, _, body) => capturedBody = body)
            .Returns(Task.CompletedTask);

        await authService.ForgotPasswordAsync(new ForgotPasswordDto { Email = "bob@test.com" });
        var otp = Regex.Match(capturedBody!, @">(\d{6})<").Groups[1].Value;

        // Wrong OTP -> throws
        await Assert.ThrowsAsync<BadRequestException>(() => authService.ResetPasswordAsync(new ResetPasswordDto
        {
            Email = "bob@test.com",
            Otp = "000000",
            NewPassword = "NewPass456!"
        }));

        // Valid OTP -> resets password & clears refresh token
        var resetOk = await authService.ResetPasswordAsync(new ResetPasswordDto
        {
            Email = "bob@test.com",
            Otp = otp,
            NewPassword = "NewPass456!"
        });
        resetOk.Should().BeTrue();
        user.RefreshToken.Should().BeNull();
        user.PasswordResetTokenHash.Should().BeNull();
        BCrypt.Net.BCrypt.Verify("NewPass456!", user.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task RefreshAsync_AcceptsExpiredJwt_RotatesToken_AndRevokesLockedUser()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);
        var authService = CreateAuthService(uow);

        var initial = await authService.RegisterAsync(new RegisterDto
        {
            Username = "carol",
            Email = "carol@test.com",
            Password = "Password123!"
        });
        var carol = db.Users.Single(u => u.Username == "carol");

        // Must accept EXPIRED JWT token
        var expiredAccessToken = BuildExpiredJwt(carol.Id);
        var refreshed = await authService.RefreshAsync(new RefreshTokenDto
        {
            AccessToken = expiredAccessToken,
            RefreshToken = initial.RefreshToken
        });

        refreshed.Token.Should().NotBeNullOrWhiteSpace();
        refreshed.RefreshToken.Should().NotBe(initial.RefreshToken);

        // Replay old refresh token -> 401
        Func<Task> replayOldToken = () => authService.RefreshAsync(new RefreshTokenDto
        {
            AccessToken = expiredAccessToken,
            RefreshToken = initial.RefreshToken
        });
        (await replayOldToken.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Lock user -> 401 and clears stored RefreshToken
        carol.Status = false;
        await db.SaveChangesAsync();

        Func<Task> lockedRefresh = () => authService.RefreshAsync(new RefreshTokenDto
        {
            AccessToken = refreshed.Token,
            RefreshToken = refreshed.RefreshToken
        });
        (await lockedRefresh.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        carol.RefreshToken.Should().BeNull();
    }
}
