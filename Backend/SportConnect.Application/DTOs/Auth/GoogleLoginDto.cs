using System.ComponentModel.DataAnnotations;

namespace SportConnect.Application.DTOs.Auth;

public class GoogleLoginDto
{
    [Required(ErrorMessage = "Lỗi xác thực Token.")]
    public string Token { get; set; } = string.Empty;
}
