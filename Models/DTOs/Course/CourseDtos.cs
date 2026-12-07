using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Models.DTOs.Course;

public class CreateCourseDto
{
    [Required]
    public string CourseCode { get; set; } = string.Empty;

    [Required]
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [Range(1, 10)]
    public int Credits { get; set; } = 3;

    [Range(1, 200)]
    public int MaxCapacity { get; set; } = 40;

    public Guid? InstructorId { get; set; }
    public string Semester { get; set; } = "Semester 1 - 2026";
    public int RecommendedSemester { get; set; } = 1;
    public string MajorCode { get; set; } = "ALL";
    public List<string> PrerequisiteCodes { get; set; } = new();
}

public class UpdateCourseDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int? Credits { get; set; }
    public int? MaxCapacity { get; set; }
    public Guid? InstructorId { get; set; }
    public string? Semester { get; set; }
    public bool? IsOpenForEnrollment { get; set; }
    public int? RecommendedSemester { get; set; }
    public string? MajorCode { get; set; }
    public List<string>? PrerequisiteCodes { get; set; }
}

public class CourseDto
{
    public Guid Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int MaxCapacity { get; set; }
    public int EnrolledCount { get; set; }
    public Guid? InstructorId { get; set; }
    public string? InstructorName { get; set; }
    public string Semester { get; set; } = string.Empty;
    public bool IsOpenForEnrollment { get; set; }
    public int RecommendedSemester { get; set; }
    public string MajorCode { get; set; } = "ALL";
    public List<string> PrerequisiteCodes { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
