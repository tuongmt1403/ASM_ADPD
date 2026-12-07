using StudentManagement.Models.Enums;

namespace StudentManagement.Models.Entities;

public class StudentUser : User
{
    public string StudentCode { get; set; } = string.Empty;
    public string Major { get; set; } = "Software Engineering";
    public string AcademicYear { get; set; } = "2024-2028";
    public string StudyStatus { get; set; } = "Active"; // Active, Suspended, DroppedOut, Graduated
    public string AdminClass { get; set; } = "SE1801";
    public int TotalCompletedCredits { get; set; } = 0;
    public double? GPA { get; set; }
    public DateTime? DateOfBirth { get; set; }

    public StudentUser()
    {
        Role = UserRole.Student;
    }

    public StudentUser(
        string email, 
        string passwordHash, 
        string fullName, 
        string studentCode, 
        string major = "Software Engineering", 
        string academicYear = "2024-2028", 
        DateTime? dateOfBirth = null)
        : base(email, passwordHash, fullName, UserRole.Student)
    {
        StudentCode = studentCode;
        Major = major;
        AcademicYear = academicYear;
        DateOfBirth = dateOfBirth;
    }

    public override string GetUserSummary()
    {
        return $"[Student] {StudentCode} - {FullName} ({Email}) - Major: {Major}";
    }
}
