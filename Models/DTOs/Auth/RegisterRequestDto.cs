using System.ComponentModel.DataAnnotations;
using StudentManagement.Models.Enums;

namespace StudentManagement.Models.DTOs.Auth;

public class RegisterRequestDto
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required")]
    public string FullName { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Student;

    public string? PhoneNumber { get; set; }

    // Student fields
    public string? StudentCode { get; set; }
    public string? Major { get; set; }
    public string? AcademicYear { get; set; }

    // Instructor fields
    public string? Faculty { get; set; }
    public string? AcademicDegree { get; set; }

    // Admin fields
    public string? Department { get; set; }
}
