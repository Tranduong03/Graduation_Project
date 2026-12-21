using System.ComponentModel.DataAnnotations;

namespace SportConnect.Application.DTOs.Auth;

public class ChangePasswordDto
{
    public string? OldPassword { get; set; }

    [Required(ErrorMessage = "Mật khẩu mới không được để trống.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự.")]
    public string NewPassword { get; set; } = string.Empty;
}
