using SportConnect.Application.DTOs.Auth;

namespace SportConnect.Application.Interfaces.Services;

public interface IAuthService
{
    Task<AuthResultDto> LoginAsync(LoginDto loginDto);
    Task<AuthResultDto> AdminLoginAsync(AdminLoginDto adminLoginDto); // Login + kiểm tra AdminKey + role Admin
    Task<AuthResultDto> RegisterAsync(RegisterDto registerDto);
    Task<AuthResultDto> GoogleLoginAsync(GoogleLoginDto googleLoginDto);
    Task<AuthResultDto> ExternalLoginAsync(string provider, string token);
    Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordDto changePasswordDto);
    Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<bool> ResetPasswordAsync(ResetPasswordDto dto);
    Task<string> RefreshTokenAsync(Guid userId); // Cấp lại JWT với roles mới nhất từ DB
    Task<AuthResultDto> RefreshAsync(RefreshTokenDto dto); // Silent refresh ngầm bằng Refresh Token
    Task<bool> LogoutAsync(Guid userId); // Thu hồi Refresh Token theo userId đã xác thực
    Task<bool> LogoutWithTokensAsync(RefreshTokenDto dto); // Thu hồi Refresh Token khi Access Token đã hết hạn
}
