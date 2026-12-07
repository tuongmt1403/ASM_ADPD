namespace StudentManagement.Models.Entities;

public class ClassSection : BaseEntity
{
    public string SectionCode { get; set; } = string.Empty; // e.g. "SE1801_APDP", "CS101_01"
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string Semester { get; set; } = "Fall 2026";
    
    public Guid? InstructorId { get; set; }
    public string? InstructorName { get; set; }
    
    public string Room { get; set; } = "P.302"; // Phòng học
    public string Shift { get; set; } = "Ca 1 (07:30 - 09:30)"; // Ca học
    public string DaysOfWeek { get; set; } = "Thứ 2, Thứ 5"; // Ngày trong tuần
    
    public int MaxCapacity { get; set; } = 35;
    public int EnrolledCount { get; set; } = 0;
    public bool IsGradeLocked { get; set; } = false; // Bảng điểm đã chốt chưa

    public ClassSection() { }

    public ClassSection(string sectionCode, Guid courseId, string courseCode, string courseTitle, 
                        string semester, Guid? instructorId, string? instructorName,
                        string room, string shift, string daysOfWeek, int maxCapacity = 35)
    {
        SectionCode = sectionCode;
        CourseId = courseId;
        CourseCode = courseCode;
        CourseTitle = courseTitle;
        Semester = semester;
        InstructorId = instructorId;
        InstructorName = instructorName;
        Room = room;
        Shift = shift;
        DaysOfWeek = daysOfWeek;
        MaxCapacity = maxCapacity;
    }
}
