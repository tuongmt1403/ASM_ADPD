namespace StudentManagement.Models.Entities;

public class Course : BaseEntity
{
    public string CourseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Credits { get; set; } = 3;
    public int MaxCapacity { get; set; } = 40;
    public Guid? InstructorId { get; set; }
    public string? InstructorName { get; set; }
    public string Semester { get; set; } = "Semester 1 - 2026";
    public bool IsOpenForEnrollment { get; set; } = true;
    public int RecommendedSemester { get; set; } = 1;
    public string MajorCode { get; set; } = "ALL";
    public List<string> PrerequisiteCodes { get; set; } = new();

    public Course() { }

    public Course(string courseCode, string title, string description, int credits, int maxCapacity, Guid? instructorId = null, string? instructorName = null)
    {
        CourseCode = courseCode;
        Title = title;
        Description = description;
        Credits = credits;
        MaxCapacity = maxCapacity;
        InstructorId = instructorId;
        InstructorName = instructorName;
    }
}
