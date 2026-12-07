using StudentManagement.Models.Enums;

namespace StudentManagement.Models.Entities;

public class Enrollment : BaseEntity
{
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

    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Enrolled;
    public double? Grade { get; set; } // Backward compatibility
    public double? AttendanceScore { get; set; } // 10%
    public double? AssignmentScore { get; set; } // 40%
    public double? FinalExamScore { get; set; }  // 50%
    public double? TotalScore { get; set; }
    public string? LetterGrade { get; set; } // Pass, Merit, Distinction, Fail
    public bool IsGradeLocked { get; set; } = false;

    public int AbsencesCount { get; set; } = 0;
    public int TotalSessions { get; set; } = 15;
    public string? Remarks { get; set; }

    public Enrollment() { }

    public Enrollment(Guid studentId, string studentCode, string studentName, string studentEmail,
                      Guid courseId, string courseCode, string courseTitle, string? remarks = null)
    {
        StudentId = studentId;
        StudentCode = studentCode;
        StudentName = studentName;
        StudentEmail = studentEmail;
        CourseId = courseId;
        CourseCode = courseCode;
        CourseTitle = courseTitle;
        Remarks = remarks;
        EnrolledAt = DateTime.UtcNow;
        Status = EnrollmentStatus.Enrolled;
    }
}
