using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using SportConnect.Application.DTOs.Auth;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        var result = await _authService.LoginAsync(loginDto);
        return Ok(new { Token = result.Token, RefreshToken = result.RefreshToken });
    }

    /// <summary>
    /// Admin login — yêu cầu thêm AdminKey, xác thực role Admin trong DB
    /// </summary>
    [HttpPost("admin-login")]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> AdminLogin([FromBody] AdminLoginDto dto)
    {
        var result = await _authService.AdminLoginAsync(dto);
        return Ok(new { isSuccess = true, token = result.Token, refreshToken = result.RefreshToken });
    }

    [HttpPost("register")]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
    {
        var result = await _authService.RegisterAsync(registerDto);
        return Ok(new { Message = "User registered successfully!", Token = result.Token, RefreshToken = result.RefreshToken });
    }

    [HttpPost("google-login")]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDto googleLoginDto)
    {
        var result = await _authService.GoogleLoginAsync(googleLoginDto);
        return Ok(new { Token = result.Token, RefreshToken = result.RefreshToken });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        // Trả về token mới với roles cập nhật từ DB
        var newToken = await _authService.RefreshTokenAsync(userId);
        return Ok(new { isSuccess = true, token = newToken });
    }

    /// <summary>
    /// Cấp lại JWT với roles mới nhất từ DB (dùng sau khi admin duyệt owner)
    /// </summary>
    [Authorize]
    [HttpPost("refresh-token")]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> RefreshToken()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var newToken = await _authService.RefreshTokenAsync(userId);
        return Ok(new { isSuccess = true, token = newToken });
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenDto dto)
    {
        var result = await _authService.RefreshAsync(dto);
        return Ok(result);
    }

    /// <summary>
    /// Đăng xuất — thu hồi Refresh Token trên cơ sở dữ liệu
    /// </summary>
    [HttpPost("logout")]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> Logout(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshTokenDto? dto = null)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userIdClaim) && Guid.TryParse(userIdClaim, out var userId))
        {
            await _authService.LogoutAsync(userId);
            return Ok(new { isSuccess = true, message = "Đăng xuất thành công." });
        }

        if (dto != null && !string.IsNullOrWhiteSpace(dto.AccessToken) && !string.IsNullOrWhiteSpace(dto.RefreshToken))
        {
            await _authService.LogoutWithTokensAsync(dto);
            return Ok(new { isSuccess = true, message = "Đăng xuất thành công." });
        }

        return Unauthorized(new { isSuccess = false, message = "Phiên đăng nhập không hợp lệ." });
    }

    [Authorize]
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { Message = "User is not authorized." });

        await _authService.ChangePasswordAsync(userId, dto);
        return Ok(new { Message = "Đổi mật khẩu thành công!" });
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest(new { isSuccess = false, message = "Email không được để trống." });

        await _authService.ForgotPasswordAsync(dto);
        return Ok(new { isSuccess = true, message = "Nếu email tồn tại trong hệ thống, mã xác thực đã được gửi vào email của bạn." });
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        await _authService.ResetPasswordAsync(dto);
        return Ok(new { isSuccess = true, message = "Đặt lại mật khẩu thành công!" });
    }
}
