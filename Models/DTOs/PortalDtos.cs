using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Models.DTOs.Portal;

// 1. Exam Schedule DTOs
public class ExamScheduleDto
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public Guid? SectionId { get; set; }
    public string SectionCode { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public DateTime ExamDate { get; set; }
    public string ExamTime { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public string ExamFormat { get; set; } = string.Empty;
    public Guid? ProctorId { get; set; }
    public string ProctorName { get; set; } = string.Empty;
    public string? Note { get; set; }
    public bool IsEligible { get; set; } = true;
    public string EligibilityNote { get; set; } = "Đủ điều kiện dự thi";
}

public class CreateExamScheduleDto
{
    [Required]
    public Guid CourseId { get; set; }
    public Guid? SectionId { get; set; }
    public string Semester { get; set; } = "Fall 2026";
    [Required]
    public DateTime ExamDate { get; set; }
    [Required]
    public string ExamTime { get; set; } = "08:00 - 09:30";
    [Required]
    public string Room { get; set; } = string.Empty;
    public string ExamFormat { get; set; } = "Thực hành Lab";
    public Guid? ProctorId { get; set; }
    public string? Note { get; set; }
}

// 2. Tuition Fee DTOs
public class TuitionFeeDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount => Math.Max(0, Amount - PaidAmount);
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = "Unpaid";
    public DateTime? PaidAt { get; set; }
    public string? TransactionCode { get; set; }
}

public class CreateTuitionFeeDto
{
    public Guid? StudentId { get; set; } // Null = apply to all active students
    [Required]
    public string Semester { get; set; } = "Fall 2026";
    [Required]
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    [Range(1000, 500000000)]
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; } = DateTime.UtcNow.AddDays(30);
}

public class PayTuitionDto
{
    public string PaymentMethod { get; set; } = "VietQR / Chuyển khoản ngân hàng";
}

// 3. Course Material DTOs
public class CourseMaterialDto
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public bool IsLocalFile { get; set; }
    public string UploadedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreateCourseMaterialDto
{
    [Required]
    public Guid CourseId { get; set; }
    [Required]
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = "Slide";
    public string Description { get; set; } = string.Empty;
    [Required]
    public string FileUrl { get; set; } = string.Empty;
}

// 4. Conduct Score DTOs
public class ConductScoreDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public int Score { get; set; }
    public string Rank { get; set; } = string.Empty;
    public string ActivitiesSummary { get; set; } = string.Empty;
    public string UpdatedBy { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

public class UpsertConductScoreDto
{
    [Required]
    public Guid StudentId { get; set; }
    [Required]
    public string Semester { get; set; } = "Fall 2026";
    [Range(0, 100)]
    public int Score { get; set; }
    public string ActivitiesSummary { get; set; } = string.Empty;
}
