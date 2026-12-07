using StudentManagement.Models.Enums;

namespace StudentManagement.Models.DTOs.Auth;

public class UserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? PersonalEmail { get; set; }
    public string? Address { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    // Student specific
    public string? StudentCode { get; set; }
    public string? Major { get; set; }
    public string? AcademicYear { get; set; }
    public string? StudyStatus { get; set; }
    public string? AdminClass { get; set; }
    public int TotalCompletedCredits { get; set; }
    public double? GPA { get; set; }

    // Instructor specific
    public string? Faculty { get; set; }
    public string? AcademicDegree { get; set; }

    // Admin specific
    public string? Department { get; set; }
}
