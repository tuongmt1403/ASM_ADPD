using StudentManagement.Models.Enums;

namespace StudentManagement.Models.Entities;

public class InstructorUser : User
{
    public string Faculty { get; set; } = "Information Technology";
    public string AcademicDegree { get; set; } = "Master";

    public InstructorUser()
    {
        Role = UserRole.Instructor;
    }

    public InstructorUser(string email, string passwordHash, string fullName, string faculty = "Information Technology", string academicDegree = "Master")
        : base(email, passwordHash, fullName, UserRole.Instructor)
    {
        Faculty = faculty;
        AcademicDegree = academicDegree;
    }

    public override string GetUserSummary()
    {
        return $"[Instructor] {AcademicDegree}. {FullName} ({Email}) - Faculty: {Faculty}";
    }
}
