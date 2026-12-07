namespace StudentManagement.Models.Entities;

public class AttendanceSession : BaseEntity
{
    public Guid SectionId { get; set; }
    public string SectionCode { get; set; } = string.Empty;
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public int LessonNumber { get; set; } = 1;
    public string Topic { get; set; } = string.Empty;
    public Guid InstructorId { get; set; }

    public AttendanceSession() { }
}

public class AttendanceRecord : BaseEntity
{
    public Guid SessionId { get; set; }
    public Guid SectionId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Status { get; set; } = "Present"; // "Present", "Absent", "Late"
    public string? Remarks { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public DateTime MarkedAt { get; set; } = DateTime.UtcNow;

    public AttendanceRecord() { }
}
