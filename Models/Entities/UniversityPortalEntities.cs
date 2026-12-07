namespace StudentManagement.Models.Entities;

/// <summary>
/// Represents an official university exam schedule for a course/class section.
/// </summary>
public class ExamSchedule : BaseEntity
{
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public Guid? SectionId { get; set; }
    public string SectionCode { get; set; } = string.Empty;
    public string Semester { get; set; } = "Fall 2026";
    public DateTime ExamDate { get; set; }
    public string ExamTime { get; set; } = "08:00 - 09:30";
    public string Room { get; set; } = string.Empty;
    public string ExamFormat { get; set; } = "Thực hành Lab"; // Trắc nghiệm, Tự luận, Thực hành Lab, Bảo vệ đồ án
    public Guid? ProctorId { get; set; }
    public string ProctorName { get; set; } = string.Empty;
    public string? Note { get; set; }

    public ExamSchedule() { }

    public ExamSchedule(Guid courseId, string courseCode, string courseTitle, Guid? sectionId, string sectionCode,
        string semester, DateTime examDate, string examTime, string room, string examFormat,
        Guid? proctorId, string proctorName, string? note = null)
    {
        CourseId = courseId;
        CourseCode = courseCode;
        CourseTitle = courseTitle;
        SectionId = sectionId;
        SectionCode = sectionCode;
        Semester = semester;
        ExamDate = examDate;
        ExamTime = examTime;
        Room = room;
        ExamFormat = examFormat;
        ProctorId = proctorId;
        ProctorName = proctorName;
        Note = note;
    }
}

/// <summary>
/// Represents a student's tuition fee or academic invoice item.
/// </summary>
public class TuitionFee : BaseEntity
{
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Semester { get; set; } = "Fall 2026";
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = "Unpaid"; // Unpaid, Paid, Overdue
    public DateTime? PaidAt { get; set; }
    public string? TransactionCode { get; set; }

    public TuitionFee() { }

    public TuitionFee(Guid studentId, string studentCode, string studentName, string semester,
        string title, string description, decimal amount, DateTime dueDate)
    {
        StudentId = studentId;
        StudentCode = studentCode;
        StudentName = studentName;
        Semester = semester;
        Title = title;
        Description = description;
        Amount = amount;
        PaidAmount = 0;
        DueDate = dueDate;
        Status = "Unpaid";
    }
}

/// <summary>
/// Represents a syllabus, lecture slide, lab guide, or reference material for a course.
/// </summary>
public class CourseMaterial : BaseEntity
{
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = "Slide"; // Syllabus, Slide, Lab, Reference
    public string Description { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long FileSizeBytes { get; set; }
    public string UploadedBy { get; set; } = string.Empty;
    public Guid UploaderId { get; set; }

    public CourseMaterial() { }

    public CourseMaterial(Guid courseId, string courseCode, string courseTitle, string title,
        string category, string description, string fileUrl, Guid uploaderId, string uploadedBy,
        string fileName = "", string storedFileName = "", string contentType = "application/octet-stream", long fileSizeBytes = 0)
    {
        CourseId = courseId;
        CourseCode = courseCode;
        CourseTitle = courseTitle;
        Title = title;
        Category = category;
        Description = description;
        FileUrl = fileUrl;
        UploaderId = uploaderId;
        UploadedBy = uploadedBy;
        FileName = fileName;
        StoredFileName = storedFileName;
        ContentType = contentType;
        FileSizeBytes = fileSizeBytes;
    }
}

/// <summary>
/// Represents a student's Conduct / Training Point (Điểm rèn luyện) for a semester.
/// </summary>
public class ConductScore : BaseEntity
{
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Semester { get; set; } = "Fall 2026";
    public int Score { get; set; } // 0 - 100
    public string Rank { get; set; } = "Tốt"; // Xuất sắc, Tốt, Khá, Trung bình, Yếu
    public string ActivitiesSummary { get; set; } = string.Empty;
    public string UpdatedBy { get; set; } = "Phòng Công tác Sinh viên";

    public ConductScore() { }

    public ConductScore(Guid studentId, string studentCode, string studentName, string semester,
        int score, string activitiesSummary, string updatedBy = "Phòng Công tác Sinh viên")
    {
        StudentId = studentId;
        StudentCode = studentCode;
        StudentName = studentName;
        Semester = semester;
        Score = Math.Clamp(score, 0, 100);
        Rank = ComputeRank(Score);
        ActivitiesSummary = activitiesSummary;
        UpdatedBy = updatedBy;
    }

    public static string ComputeRank(int score)
    {
        if (score >= 90) return "Xuất sắc";
        if (score >= 80) return "Tốt";
        if (score >= 65) return "Khá";
        if (score >= 50) return "Trung bình";
        return "Yếu";
    }
}
