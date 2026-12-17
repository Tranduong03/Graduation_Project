using SportConnect.Application.DTOs.Auth;

namespace SportConnect.Application.Interfaces.Services;

public interface IPasswordResetService
{
    Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<bool> ResetPasswordAsync(ResetPasswordDto dto);
}
