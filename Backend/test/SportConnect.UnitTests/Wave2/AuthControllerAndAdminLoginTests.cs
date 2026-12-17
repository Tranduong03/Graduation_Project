using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using SportConnect.API.Controllers;
using SportConnect.API.Middleware;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Auth;

namespace SportConnect.UnitTests.Wave2;

public class AuthControllerAndAdminLoginTests
{
    private static IOptions<JwtSettings> BuildJwtOptions() =>
        Options.Create(new JwtSettings
        {
            SecretKey = "ThisIsAVeryLongSecretKeyForSportConnectUnitTests12345!",
            Issuer = "SportConnect.Test",
            Audience = "SportConnect.Client",
            ExpiryMinutes = 60,
            RefreshTokenExpiryDays = 7
        });

    private static AuthService CreateAuthService(IUnitOfWork uow, IOptions<AdminSettings> adminOptions)
    {
        var jwtOptions = BuildJwtOptions();
        return new AuthService(
            uow,
            jwtOptions,
            adminOptions,
            new JwtTokenService(uow, jwtOptions),
            new PasswordResetService(uow, Mock.Of<IEmailService>(), jwtOptions),
            Array.Empty<IExternalAuthProvider>());
    }

    [Fact]
    public void AuthController_DoesNotDependOnIConfiguration()
    {
        var ctorParams = typeof(AuthController)
            .GetConstructors()
            .SelectMany(c => c.GetParameters())
            .Select(p => p.ParameterType)
            .ToList();

        ctorParams.Should().Contain(typeof(IAuthService));
        ctorParams.Should().NotContain(typeof(IConfiguration));
    }

    [Theory]
    [InlineData("WRONG_KEY", "SUPER_SECRET_ADMIN_KEY")]
    [InlineData("", "SUPER_SECRET_ADMIN_KEY")]
    [InlineData("YOUR_ADMIN_SECRET_KEY", "YOUR_ADMIN_SECRET_KEY")]
    [InlineData("ANY", "")]
    public async Task AuthService_AdminLoginAsync_RejectsInvalidOrPlaceholderAdminKeyWith401(
        string providedKey,
        string configuredKey)
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);
        var adminOptions = Options.Create(new AdminSettings { SecretKey = configuredKey });
        var authService = CreateAuthService(uow, adminOptions);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            authService.AdminLoginAsync(new AdminLoginDto
            {
                Username = "admin",
                Password = "123",
                AdminKey = providedKey
            }));

        ex.ErrorCode.Should().Be(ErrorCodes.AuthInvalidAdminKey);

        // Verify exact 401 JSON payload via GlobalExceptionMiddleware
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Headers["Accept-Language"] = "vi";

        var middleware = new GlobalExceptionMiddleware(
            _ => throw ex,
            NullLogger<GlobalExceptionMiddleware>.Instance,
            new JsonLocalizationService());

        await middleware.InvokeAsync(context);
        context.Response.StatusCode.Should().Be(401);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var doc = JsonDocument.Parse(await new StreamReader(context.Response.Body).ReadToEndAsync());
        doc.RootElement.GetProperty("isSuccess").GetBoolean().Should().BeFalse();
        doc.RootElement.GetProperty("message").GetString().Should().Be("Admin key không hợp lệ.");
    }

    [Fact]
    public async Task AuthController_AdminLogin_DelegatesDirectlyToIAuthService()
    {
        var dto = new AdminLoginDto { Username = "admin", Password = "123", AdminKey = "SECRET" };
        var authMock = new Mock<IAuthService>();
        authMock.Setup(a => a.AdminLoginAsync(dto))
            .ReturnsAsync(new AuthResultDto { Token = "jwt-token", RefreshToken = "refresh-token" });

        var controller = new AuthController(authMock.Object);
        var result = (await controller.AdminLogin(dto)).Should().BeOfType<OkObjectResult>().Subject;
        var json = JsonSerializer.Serialize(result.Value);
        json.Should().Contain("jwt-token");
        authMock.Verify(a => a.AdminLoginAsync(dto), Times.Once);
    }

    [Fact]
    public async Task AuthService_AdminLoginAsync_Localizes401ToEnglish_AndHandlesNullOrEmailInputs()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var adminRole = new Role { RoleName = AppRoles.Admin };
        var adminUser = new User
        {
            Username = "rootadmin",
            Email = "root@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass123!"),
            Status = true
        };
        db.Roles.Add(adminRole);
        db.Users.Add(adminUser);
        db.UserRoles.Add(new UserRole { UserId = adminUser.Id, RoleId = adminRole.Id });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var adminOptions = Options.Create(new AdminSettings { SecretKey = "REAL_ADMIN_SECRET" });
        var authService = CreateAuthService(uow, adminOptions);

        // Null DTO throws UnauthorizedException (not NullReferenceException)
        var nullEx = await Assert.ThrowsAsync<UnauthorizedException>(() => authService.AdminLoginAsync(null!));

        // Verify English 401 translation via GlobalExceptionMiddleware
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Headers["Accept-Language"] = "en-US";
        var middleware = new GlobalExceptionMiddleware(
            _ => throw nullEx,
            NullLogger<GlobalExceptionMiddleware>.Instance,
            new JsonLocalizationService());
        await middleware.InvokeAsync(context);
        context.Response.StatusCode.Should().Be(401);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var doc = JsonDocument.Parse(await new StreamReader(context.Response.Body).ReadToEndAsync());
        doc.RootElement.GetProperty("message").GetString().Should().Be("Invalid admin key.");

        // Null/blank username or password returns BadRequestException cleanly
        await Assert.ThrowsAsync<BadRequestException>(() => authService.AdminLoginAsync(new AdminLoginDto
        {
            Username = null!,
            Password = null!,
            AdminKey = "REAL_ADMIN_SECRET"
        }));

        // Valid admin login by Email succeeds
        var loginResult = await authService.AdminLoginAsync(new AdminLoginDto
        {
            Username = "root@test.com",
            Password = "Pass123!",
            AdminKey = "REAL_ADMIN_SECRET"
        });
        loginResult.Token.Should().NotBeNullOrWhiteSpace();

        // Locked admin & no-password admin rejected cleanly
        var lockedAdmin = new User
        {
            Username = "lockedadmin",
            Email = "lockedadmin@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass123!"),
            Status = false
        };
        var googleOnlyAdmin = new User
        {
            Username = "googleadmin",
            Email = "googleadmin@test.com",
            PasswordHash = null,
            Status = true
        };
        db.Users.AddRange(lockedAdmin, googleOnlyAdmin);
        db.UserRoles.AddRange(
            new UserRole { UserId = lockedAdmin.Id, RoleId = adminRole.Id },
            new UserRole { UserId = googleOnlyAdmin.Id, RoleId = adminRole.Id });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenException>(() => authService.AdminLoginAsync(new AdminLoginDto
        {
            Username = "lockedadmin",
            Password = "Pass123!",
            AdminKey = "REAL_ADMIN_SECRET"
        }));

        (await Assert.ThrowsAsync<BadRequestException>(() => authService.AdminLoginAsync(new AdminLoginDto
        {
            Username = "googleadmin",
            Password = "Pass123!",
            AdminKey = "REAL_ADMIN_SECRET"
        }))).ErrorCode.Should().Be(ErrorCodes.AuthNoValidPassword);
    }
}
