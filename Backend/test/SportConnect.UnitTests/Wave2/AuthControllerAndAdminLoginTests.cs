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

    private static AuthService CreateAuthService(IUnitOfWork uow)
    {
        var jwtOptions = BuildJwtOptions();
        return new AuthService(
            uow,
            jwtOptions,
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

    [Fact]
    public async Task AuthController_AdminLogin_DelegatesDirectlyToIAuthService()
    {
        var dto = new LoginDto { UsernameOrEmail = "admin", Password = "123" };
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
    public async Task AuthService_AdminLoginAsync_HandlesNullOrEmailInputs_AndRejectsLockedOrNoPasswordAdmin()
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
        var authService = CreateAuthService(uow);

        // Null DTO throws BadRequestException (not NullReferenceException)
        var nullEx = await Assert.ThrowsAsync<BadRequestException>(() => authService.AdminLoginAsync(null!));
        nullEx.ErrorCode.Should().Be(ErrorCodes.AuthInvalidCredentials);

        // Verify English 400 translation via GlobalExceptionMiddleware
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Headers["Accept-Language"] = "en-US";
        var middleware = new GlobalExceptionMiddleware(
            _ => throw nullEx,
            NullLogger<GlobalExceptionMiddleware>.Instance,
            new JsonLocalizationService());
        await middleware.InvokeAsync(context);
        context.Response.StatusCode.Should().Be(400);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var doc = JsonDocument.Parse(await new StreamReader(context.Response.Body).ReadToEndAsync());
        doc.RootElement.GetProperty("isSuccess").GetBoolean().Should().BeFalse();

        // Null/blank username or password returns BadRequestException cleanly
        await Assert.ThrowsAsync<BadRequestException>(() => authService.AdminLoginAsync(new LoginDto
        {
            UsernameOrEmail = null!,
            Password = null!
        }));

        // Valid admin login by Email succeeds
        var loginResult = await authService.AdminLoginAsync(new LoginDto
        {
            UsernameOrEmail = "root@test.com",
            Password = "Pass123!"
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

        await Assert.ThrowsAsync<ForbiddenException>(() => authService.AdminLoginAsync(new LoginDto
        {
            UsernameOrEmail = "lockedadmin",
            Password = "Pass123!"
        }));

        (await Assert.ThrowsAsync<BadRequestException>(() => authService.AdminLoginAsync(new LoginDto
        {
            UsernameOrEmail = "googleadmin",
            Password = "Pass123!"
        }))).ErrorCode.Should().Be(ErrorCodes.AuthNoValidPassword);
    }
}
