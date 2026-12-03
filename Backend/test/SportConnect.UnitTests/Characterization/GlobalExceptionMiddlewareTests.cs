using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SportConnect.API.Middleware;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Services;

namespace SportConnect.UnitTests.Characterization;

public class GlobalExceptionMiddlewareTests
{
    private static readonly JsonLocalizationService SharedLocalizer = new();

    private static async Task<(int StatusCode, string Message, bool IsSuccess)> InvokeMiddlewareAsync(
        Exception exceptionToThrow,
        string? acceptLanguage = null)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        if (acceptLanguage != null)
        {
            context.Request.Headers["Accept-Language"] = acceptLanguage;
        }

        var middleware = new GlobalExceptionMiddleware(
            _ => throw exceptionToThrow,
            NullLogger<GlobalExceptionMiddleware>.Instance,
            SharedLocalizer);

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync();
        using var json = JsonDocument.Parse(body);

        return (
            context.Response.StatusCode,
            json.RootElement.GetProperty("message").GetString() ?? string.Empty,
            json.RootElement.GetProperty("isSuccess").GetBoolean()
        );
    }

    [Theory]
    [InlineData("Tài khoản hoặc mật khẩu không đúng.", "Invalid username/email or password.")]
    [InlineData("Tài khoản của bạn đã bị khóa.", "Your account has been locked.")]
    [InlineData("Tài khoản không có mật khẩu hợp lệ.", "Account does not have a valid password.")]
    [InlineData("Bạn không có quyền truy cập trang quản trị.", "You do not have permission to access the admin panel.")]
    [InlineData("Vui lòng nhập Email hoặc Số điện thoại.", "Please enter Email or Phone number.")]
    [InlineData("Username, Email hoặc Số điện thoại đã tồn tại.", "Username, Email or Phone number already exists.")]
    [InlineData("Mật khẩu cũ không chính xác.", "Incorrect old password.")]
    [InlineData("Mật khẩu mới phải có ít nhất 6 ký tự.", "New password must be at least 6 characters.")]
    [InlineData("Email không được để trống.", "Email is required.")]
    [InlineData("Mã xác thực không hợp lệ hoặc đã hết hạn.", "Invalid or expired verification code.")]
    [InlineData("Không tìm thấy tài khoản với email này.", "Account with this email not found.")]
    [InlineData("Không tìm thấy tài khoản với số điện thoại này.", "Account with this phone number not found.")]
    [InlineData("Vui lòng cung cấp Email hoặc Số điện thoại.", "Please provide Email or Phone number.")]
    [InlineData("Bạn không có quyền truy cập.", "You do not have permission to access.")]
    [InlineData("Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.", "A system error occurred. Please try again later.")]
    public async Task AppException_TranslatesAllKnownVietnameseMessagesToEnglish(string viMessage, string expectedEn)
    {
        var ex = new AppException(viMessage, HttpStatusCode.BadRequest);

        var (status, msg, isSuccess) = await InvokeMiddlewareAsync(ex, "en-US");

        status.Should().Be(400);
        isSuccess.Should().BeFalse();
        msg.Should().Be(expectedEn);
    }

    [Theory]
    [InlineData("Invalid username/email or password.", "Tài khoản hoặc mật khẩu không đúng.", null)]
    [InlineData("User not found.", "Không tìm thấy người dùng.", "")]
    [InlineData("Invalid Google token.", "Token Google không hợp lệ.", "vi-VN")]
    [InlineData("Google token did not contain an email.", "Token Google không chứa email.", "vi")]
    public async Task AppException_TranslatesKnownEnglishToVietnamese_WhenNoAcceptLanguageOrVi(
        string enMessage,
        string expectedVi,
        string? acceptLanguage)
    {
        var ex = new AppException(enMessage, HttpStatusCode.BadRequest);

        var (status, msg, isSuccess) = await InvokeMiddlewareAsync(ex, acceptLanguage);

        status.Should().Be(400);
        isSuccess.Should().BeFalse();
        msg.Should().Be(expectedVi);
    }

    [Fact]
    public async Task NotFoundException_And_KeyNotFoundException_Return404()
    {
        var (status1, msg1, _) = await InvokeMiddlewareAsync(new NotFoundException("Không tìm thấy thông tin người dùng."), "vi");
        var (status2, msg2, isSuccess2) = await InvokeMiddlewareAsync(new KeyNotFoundException("User not found."), null);

        status1.Should().Be(404);
        msg1.Should().Be("Không tìm thấy thông tin người dùng.");

        status2.Should().Be(404);
        isSuccess2.Should().BeFalse();
        msg2.Should().Be("Không tìm thấy người dùng.");
    }

    [Fact]
    public async Task UnauthorizedAccessException_Returns401Localized()
    {
        var (statusEn, msgEn, _) = await InvokeMiddlewareAsync(new UnauthorizedAccessException(), "en");
        var (statusVi, msgVi, _) = await InvokeMiddlewareAsync(new UnauthorizedAccessException(), "vi");

        statusEn.Should().Be(401);
        msgEn.Should().Be("You do not have permission to access.");
        statusVi.Should().Be(401);
        msgVi.Should().Be("Bạn không có quyền truy cập.");
    }

    [Fact]
    public async Task UnhandledException_Returns500Localized()
    {
        var (statusEn, msgEn, isSuccess) = await InvokeMiddlewareAsync(new InvalidOperationException("boom"), "en");
        var (statusVi, msgVi, _) = await InvokeMiddlewareAsync(new InvalidOperationException("boom"), null);

        statusEn.Should().Be(500);
        isSuccess.Should().BeFalse();
        msgEn.Should().Be("A system error occurred. Please try again later.");
        statusVi.Should().Be(500);
        msgVi.Should().Be("Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.");
    }
}
