using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Models.DTOs.Academic;

// 1. Major DTOs
public class MajorDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int TotalCreditsRequired { get; set; }
}

public class CreateMajorDto
{
    [Required]
    public string Code { get; set; } = string.Empty;
    [Required]
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int TotalCreditsRequired { get; set; } = 120;
}

// 2. ClassSection DTOs
public class ClassSectionDto
{
    public Guid Id { get; set; }
    public string SectionCode { get; set; } = string.Empty;
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public Guid? InstructorId { get; set; }
    public string? InstructorName { get; set; }
    public string Room { get; set; } = string.Empty;
    public string Shift { get; set; } = string.Empty;
    public string DaysOfWeek { get; set; } = string.Empty;
    public int MaxCapacity { get; set; }
    public int EnrolledCount { get; set; }
    public bool IsGradeLocked { get; set; }
}

public class CreateClassSectionDto
{
    [Required]
    public string SectionCode { get; set; } = string.Empty;
    [Required]
    public Guid CourseId { get; set; }
    public string Semester { get; set; } = "Fall 2026";
    public Guid? InstructorId { get; set; }
    public string Room { get; set; } = "P.302";
    public string Shift { get; set; } = "Ca 1 (07:30 - 09:30)";
    public string DaysOfWeek { get; set; } = "Thứ 2, Thứ 5";
    public int MaxCapacity { get; set; } = 35;
}

public class AssignStudentSectionDto
{
    [Required]
    public Guid StudentId { get; set; }
    [Required]
    public Guid SectionId { get; set; }
}

// 3. Attendance DTOs
public class AttendanceSessionDto
{
    public Guid Id { get; set; }
    public Guid SectionId { get; set; }
    public string SectionCode { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int LessonNumber { get; set; }
    public string Topic { get; set; } = string.Empty;
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public int LateCount { get; set; }
}

public class CreateAttendanceSessionDto
{
    [Required]
    public Guid SectionId { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public int LessonNumber { get; set; } = 1;
    public string Topic { get; set; } = string.Empty;
}

public class AttendanceRecordItemDto
{
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Status { get; set; } = "Present"; // Present, Absent, Late
    public string? Remarks { get; set; }
}

public class SaveAttendanceRecordsDto
{
    [Required]
    public Guid SessionId { get; set; }
    public List<AttendanceRecordItemDto> Records { get; set; } = new();
}

public class StudentAttendanceSummaryDto
{
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public int TotalSessions { get; set; }
    public int AbsencesCount { get; set; }
    public double AbsenceRate { get; set; }
    public bool IsBannedFromExam { get; set; } // > 20%
}

// 4. Grade DTOs
public class GradeRecordDto
{
    public Guid EnrollmentId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string? SectionCode { get; set; }
    public double? AttendanceScore { get; set; }
    public double? AssignmentScore { get; set; }
    public double? FinalExamScore { get; set; }
    public double? TotalScore { get; set; }
    public string? LetterGrade { get; set; }
    public bool IsLocked { get; set; }
}

public class UpdateComponentGradesDto
{
    [Required]
    public Guid EnrollmentId { get; set; }
    public double? AttendanceScore { get; set; }
    public double? AssignmentScore { get; set; }
    public double? FinalExamScore { get; set; }
}

// 5. Student Request DTOs
public class StudentRequestDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string Status { get; set; } = "Pending";
    public string? AdminFeedback { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewerName { get; set; }
}

public class CreateStudentRequestDto
{
    [Required]
    public string RequestType { get; set; } = "SectionChange";
    [Required]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
}

public class ReviewStudentRequestDto
{
    [Required]
    public string Status { get; set; } = "Approved"; // "Approved" or "Rejected"
    public string? Feedback { get; set; }
}

// 6. Notifications & Announcements DTOs
public class NotificationDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Type { get; set; } = "System";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AnnouncementDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = "Academic";
    public string AuthorName { get; set; } = "Phòng Đào Tạo";
    public bool IsPinned { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateAnnouncementDto
{
    [Required]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = "Academic";
    public bool IsPinned { get; set; } = false;
}

// 7. Student Search & Pagination DTO
public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = new List<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / (PageSize > 0 ? PageSize : 10));
}
