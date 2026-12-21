using System.ComponentModel.DataAnnotations;

namespace SportConnect.Application.DTOs.Auth;

public class LoginDto
{
    [Required(ErrorMessage = "Tài khoản không được để trống.")]
    public string UsernameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu không được để trống.")]
    public string Password { get; set; } = string.Empty;
}
