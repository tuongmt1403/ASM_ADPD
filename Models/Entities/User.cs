using StudentManagement.Models.Enums;

namespace StudentManagement.Models.Entities;

public abstract class User : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string? PhoneNumber { get; set; }
    public string? PersonalEmail { get; set; }
    public string? Address { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; } = true;

    protected User() { }

    protected User(string email, string passwordHash, string fullName, UserRole role)
    {
        Email = email;
        PasswordHash = passwordHash;
        FullName = fullName;
        Role = role;
    }

    /// <summary>
    /// Demonstrating Polymorphism: Each user type provides its own summary description.
    /// </summary>
    public abstract string GetUserSummary();
}
