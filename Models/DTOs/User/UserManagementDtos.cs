using System.ComponentModel.DataAnnotations;
using StudentManagement.Models.Enums;

namespace StudentManagement.Models.DTOs.User;

public class CreateUserDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    public string? PhoneNumber { get; set; }

    // Student fields
    public string? StudentCode { get; set; }
    public string? Major { get; set; }
    public string? AcademicYear { get; set; }
    public string? StudyStatus { get; set; }
    public string? AdminClass { get; set; }
    public string? Address { get; set; }
    public string? PersonalEmail { get; set; }
    public double? GPA { get; set; }

    // Instructor fields
    public string? Faculty { get; set; }
    public string? AcademicDegree { get; set; }

    // Admin fields
    public string? Department { get; set; }
}

public class UpdateUserDto
{
    public string? FullName { get; set; }
    public string? PhoneNumber { get; set; }
    public bool? IsActive { get; set; }

    // Student fields
    public string? Major { get; set; }
    public string? AcademicYear { get; set; }
    public double? GPA { get; set; }

    // Instructor fields
    public string? Faculty { get; set; }
    public string? AcademicDegree { get; set; }

    // Admin fields
    public string? Department { get; set; }
}

public class RoleDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = [];
}

public class CreateRoleDto
{
    [Required]
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = [];
}

public class BatchImportStudentItemDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Major { get; set; } = "Software Engineering";
    public string? AdminClass { get; set; } = "SE1801";
    public string? PhoneNumber { get; set; }
}

public class BatchImportStudentsDto
{
    public List<BatchImportStudentItemDto> Students { get; set; } = new();
}
