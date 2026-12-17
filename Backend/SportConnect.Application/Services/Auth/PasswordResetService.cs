using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Auth;

public class PasswordResetService : IPasswordResetService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailService _emailService;
    private readonly JwtSettings _jwtSettings;

    public PasswordResetService(
        IUnitOfWork unitOfWork,
        IEmailService emailService,
        IOptions<JwtSettings> jwtOptions)
    {
        _unitOfWork = unitOfWork;
        _emailService = emailService;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var email = dto?.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new BadRequestException("Email không được để trống.", ErrorCodes.AuthEmailRequired);
        }

        var users = await _unitOfWork.Repository<User>().FindAsync(u => u.Email == email);
        var user = users.FirstOrDefault();

        // Không tiết lộ sự tồn tại hay trạng thái tài khoản; chỉ gửi OTP khi tài khoản hợp lệ và đang hoạt động.
        if (user == null || !user.Status)
        {
            return true;
        }

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString("D6");
        user.PasswordResetTokenHash = ComputeResetTokenHash(user.Id, otp);
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddMinutes(15);

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        string subject = "Mã xác thực đặt lại mật khẩu - SportConnect";
        string body = $@"
            <h3>Xin chào {user.FullName ?? user.Username},</h3>
            <p>Bạn đã yêu cầu đặt lại mật khẩu. Mã xác thực (OTP) của bạn là:</p>
            <p style=""font-size:24px;font-weight:bold;letter-spacing:4px;"">{otp}</p>
            <p>Mã có hiệu lực trong <strong>15 phút</strong>. Mật khẩu hiện tại của bạn sẽ chỉ thay đổi sau khi bạn nhập mã xác thực này.</p>
            <p>Nếu bạn không thực hiện yêu cầu này, vui lòng bỏ qua email.</p>
            <p>Trân trọng,<br>Đội ngũ SportConnect</p>";

        try
        {
            await _emailService.SendEmailAsync(user.Email, subject, body);
        }
        catch
        {
            user.PasswordResetTokenHash = null;
            user.PasswordResetTokenExpiry = null;
            _unitOfWork.Repository<User>().Update(user);
            await _unitOfWork.CompleteAsync();
            throw;
        }

        return true;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
    {
        var email = dto?.Email?.Trim();
        var otp = dto?.Otp?.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otp))
        {
            throw new BadRequestException("Mã xác thực không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidOrExpiredOtp);
        }

        if (string.IsNullOrEmpty(dto!.NewPassword) || dto.NewPassword.Length < 6)
        {
            throw new BadRequestException("Mật khẩu mới phải có ít nhất 6 ký tự.", ErrorCodes.AuthPasswordMinLength);
        }

        var users = await _unitOfWork.Repository<User>().FindAsync(u => u.Email == email);
        var user = users.FirstOrDefault();

        if (user == null ||
            string.IsNullOrEmpty(user.PasswordResetTokenHash) ||
            !user.PasswordResetTokenExpiry.HasValue ||
            user.PasswordResetTokenExpiry.Value <= DateTime.UtcNow)
        {
            throw new BadRequestException("Mã xác thực không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidOrExpiredOtp);
        }

        AuthUserGuard.EnsureActive(user);

        var expectedHashBytes = Encoding.UTF8.GetBytes(user.PasswordResetTokenHash);
        var actualHashBytes = Encoding.UTF8.GetBytes(ComputeResetTokenHash(user.Id, otp));

        if (expectedHashBytes.Length != actualHashBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedHashBytes, actualHashBytes))
        {
            throw new BadRequestException("Mã xác thực không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidOrExpiredOtp);
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetTokenExpiry = null;
        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        return true;
    }

    private string ComputeResetTokenHash(Guid userId, string otp)
    {
        var secretKey = AuthUserGuard.RequireValidJwtSecret(_jwtSettings);
        var keyBytes = Encoding.UTF8.GetBytes(secretKey);
        var payloadBytes = Encoding.UTF8.GetBytes($"{userId:N}:{otp}");
        using var hmac = new HMACSHA256(keyBytes);
        return Convert.ToHexString(hmac.ComputeHash(payloadBytes));
    }
}
