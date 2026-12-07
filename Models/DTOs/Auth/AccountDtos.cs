using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Models.DTOs.Auth;

public class ChangePasswordDto
{
    [Required(ErrorMessage = "Mật khẩu hiện tại là bắt buộc")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu mới là bắt buộc")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự")]
    public string NewPassword { get; set; } = string.Empty;
}

public class UpdateProfileDto
{
    public string? PhoneNumber { get; set; }
    public string? PersonalEmail { get; set; }
    public string? Address { get; set; }
    public string? AvatarUrl { get; set; }
}

public class UpdateStudentStatusDto
{
    [Required]
    public string StudyStatus { get; set; } = "Active"; // Active, Suspended, DroppedOut, Graduated
}

public class ResetPasswordDto
{
    public string NewPassword { get; set; } = "123456";
}
