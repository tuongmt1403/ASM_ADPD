namespace StudentManagement.Models.Entities;

public class StudentRequest : BaseEntity
{
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;

    public string RequestType { get; set; } = "SectionChange"; // "SectionChange", "Suspension", "GradeAppeal", "StudentVerification"
    public string Title { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; } // e.g. "Chuyển từ SE1801 sang SE1802", "Môn APDP202"

    public string Status { get; set; } = "Pending"; // "Pending", "Approved", "Rejected"
    public string? AdminFeedback { get; set; }
    public Guid? ReviewedBy { get; set; }
    public string? ReviewerName { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public StudentRequest() { }
}
