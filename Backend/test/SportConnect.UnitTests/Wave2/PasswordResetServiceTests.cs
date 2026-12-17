using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Services.Auth;

namespace SportConnect.UnitTests.Wave2;

public class PasswordResetServiceTests
{
    private static IOptions<JwtSettings> BuildJwtOptions(string secret = "ResetSecretKeyForUnitTestsMustBeVeryLong12345!") =>
        Options.Create(new JwtSettings
        {
            SecretKey = secret,
            Issuer = "SportConnect.API",
            Audience = "SportConnect.App"
        });

    [Fact]
    public async Task ForgotAndResetPassword_HashesOtp_TrimsInputs_RollsBackOnEmailError_AndClearsRefreshToken()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var user = new User
        {
            Username = "bob",
            Email = "bob@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("OldPass123!"),
            RefreshToken = "old-refresh",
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
        var service = new PasswordResetService(uow, emailMock.Object, BuildJwtOptions());

        // Email failure must roll back token hash & expiry
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "bob@test.com" }));
        user.PasswordResetTokenHash.Should().BeNull();
        user.PasswordResetTokenExpiry.Should().BeNull();

        string? capturedBody = null;
        emailMock.Setup(e => e.SendEmailAsync("bob@test.com", It.IsAny<string>(), It.IsAny<string>()))
            .Callback<string, string, string>((_, _, body) => capturedBody = body)
            .Returns(Task.CompletedTask);

        (await service.ForgotPasswordAsync(new ForgotPasswordDto { Email = " bob@test.com " })).Should().BeTrue();
        user.PasswordResetTokenHash.Should().NotBeNullOrWhiteSpace();
        user.PasswordResetTokenExpiry.Should().BeAfter(DateTime.UtcNow.AddMinutes(10));

        var otp = Regex.Match(capturedBody!, @">(\d{6})<").Groups[1].Value;
        otp.Should().HaveLength(6);

        // Wrong OTP rejected
        var wrongEx = await Assert.ThrowsAsync<BadRequestException>(() => service.ResetPasswordAsync(new ResetPasswordDto
        {
            Email = "bob@test.com",
            Otp = "000000",
            NewPassword = "NewPassword123!"
        }));
        wrongEx.ErrorCode.Should().Be(ErrorCodes.AuthInvalidOrExpiredOtp);

        // Valid OTP with whitespace trims cleanly & revokes tokens
        (await service.ResetPasswordAsync(new ResetPasswordDto
        {
            Email = " bob@test.com ",
            Otp = $" {otp} ",
            NewPassword = "NewPassword123!"
        })).Should().BeTrue();

        user.PasswordResetTokenHash.Should().BeNull();
        user.PasswordResetTokenExpiry.Should().BeNull();
        user.RefreshToken.Should().BeNull();
        user.RefreshTokenExpiry.Should().BeNull();
        BCrypt.Net.BCrypt.Verify("NewPassword123!", user.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task ForgotAndResetPassword_ValidateNullBlankInputs_UnknownEmails_ExpiredOtp_LockedUser_AndSecretKey()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var lockedUser = new User
        {
            Username = "locked",
            Email = "locked@test.com",
            PasswordResetTokenHash = "HASH",
            PasswordResetTokenExpiry = DateTime.UtcNow.AddMinutes(10),
            Status = false
        };
        var expiredUser = new User
        {
            Username = "expired",
            Email = "expired@test.com",
            PasswordResetTokenHash = "HASH",
            PasswordResetTokenExpiry = DateTime.UtcNow.AddMinutes(-1),
            Status = true
        };
        var noHashUser = new User
        {
            Username = "nohash",
            Email = "nohash@test.com",
            PasswordResetTokenHash = null,
            Status = true
        };
        db.Users.AddRange(lockedUser, expiredUser, noHashUser);
        await db.SaveChangesAsync();

        var emailMock = new Mock<IEmailService>();
        using var uow = new UnitOfWork(db);
        var service = new PasswordResetService(uow, emailMock.Object, BuildJwtOptions());

        // Null DTO or blank email/OTP
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ForgotPasswordAsync(null!))).ErrorCode.Should().Be(ErrorCodes.AuthEmailRequired);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "  " }))).ErrorCode.Should().Be(ErrorCodes.AuthEmailRequired);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ResetPasswordAsync(null!))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidOrExpiredOtp);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ResetPasswordAsync(new ResetPasswordDto { Email = "", Otp = "123456", NewPassword = "NewPassword123!" }))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidOrExpiredOtp);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.ResetPasswordAsync(new ResetPasswordDto { Email = "nohash@test.com", Otp = "", NewPassword = "NewPassword123!" }))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidOrExpiredOtp);

        // Locked or unknown email returns true silently without sending mail
        (await service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "unknown@test.com" })).Should().BeTrue();
        (await service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "locked@test.com" })).Should().BeTrue();
        emailMock.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);

        // Short password
        (await Assert.ThrowsAsync<BadRequestException>(() =>
            service.ResetPasswordAsync(new ResetPasswordDto { Email = "expired@test.com", Otp = "123456", NewPassword = "123" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthPasswordMinLength);

        // Missing user, null token hash, or expired token
        (await Assert.ThrowsAsync<BadRequestException>(() =>
            service.ResetPasswordAsync(new ResetPasswordDto { Email = "ghost@test.com", Otp = "123456", NewPassword = "NewPassword123!" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthInvalidOrExpiredOtp);
        (await Assert.ThrowsAsync<BadRequestException>(() =>
            service.ResetPasswordAsync(new ResetPasswordDto { Email = "nohash@test.com", Otp = "123456", NewPassword = "NewPassword123!" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthInvalidOrExpiredOtp);
        (await Assert.ThrowsAsync<BadRequestException>(() =>
            service.ResetPasswordAsync(new ResetPasswordDto { Email = "expired@test.com", Otp = "123456", NewPassword = "NewPassword123!" })))
            .ErrorCode.Should().Be(ErrorCodes.AuthInvalidOrExpiredOtp);

        // Locked user gets ForbiddenException
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ResetPasswordAsync(new ResetPasswordDto { Email = "locked@test.com", Otp = "123456", NewPassword = "NewPassword123!" }));

        // Placeholder secret throws InvalidOperationException
        var badSecretService = new PasswordResetService(uow, emailMock.Object, BuildJwtOptions("YOUR_JWT_SECRET_KEY"));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            badSecretService.ForgotPasswordAsync(new ForgotPasswordDto { Email = "nohash@test.com" }));
    }
}
