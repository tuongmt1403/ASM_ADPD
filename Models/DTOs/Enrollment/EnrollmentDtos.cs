using System.ComponentModel.DataAnnotations;
using StudentManagement.Models.Enums;

namespace StudentManagement.Models.DTOs.Enrollment;

public class EnrollStudentDto
{
    [Required]
    public Guid StudentId { get; set; }

    [Required]
    public Guid CourseId { get; set; }

    public Guid? SectionId { get; set; }
    public string? Remarks { get; set; }
}

public class UpdateEnrollmentGradeDto
{
    [Range(0, 10)]
    public double? Grade { get; set; }

    public double? AttendanceScore { get; set; }
    public double? AssignmentScore { get; set; }
    public double? FinalExamScore { get; set; }

    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Completed;

    public string? Remarks { get; set; }
}

public class EnrollmentDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;

    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;

    public Guid? SectionId { get; set; }
    public string? SectionCode { get; set; }
    public string? Shift { get; set; }
    public string? Room { get; set; }
    public string? DaysOfWeek { get; set; }

    public DateTime EnrolledAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public double? Grade { get; set; }
    public double? AttendanceScore { get; set; }
    public double? AssignmentScore { get; set; }
    public double? FinalExamScore { get; set; }
    public double? TotalScore { get; set; }
    public string? LetterGrade { get; set; }
    public bool IsGradeLocked { get; set; }
    public int AbsencesCount { get; set; }
    public int TotalSessions { get; set; }
    public string? Remarks { get; set; }
}
