using StudentManagement.Models.Enums;

namespace StudentManagement.Models.Entities;

public class AdminUser : User
{
    public string Department { get; set; } = "Administration";

    public AdminUser()
    {
        Role = UserRole.Admin;
    }

    public AdminUser(string email, string passwordHash, string fullName, string department = "Administration")
        : base(email, passwordHash, fullName, UserRole.Admin)
    {
        Department = department;
    }

    public override string GetUserSummary()
    {
        return $"[Admin] {FullName} ({Email}) - Dept: {Department}";
    }
}
