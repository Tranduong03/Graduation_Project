using SportConnect.Application.DTOs.Auth;

namespace SportConnect.Application.Interfaces;

public interface IPasswordResetService
{
    Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<bool> ResetPasswordAsync(ResetPasswordDto dto);
}
