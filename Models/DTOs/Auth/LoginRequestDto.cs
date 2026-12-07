using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Models.DTOs.Auth;

public class LoginRequestDto
{
    [Required(ErrorMessage = "Email hoặc Mã định danh là bắt buộc")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = string.Empty;
}
