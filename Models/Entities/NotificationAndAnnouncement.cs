using StudentManagement.Models.Enums;

namespace StudentManagement.Models.Entities;

public class Notification : BaseEntity
{
    public Guid? UserId { get; set; } // Null for broadcast
    public UserRole? TargetRole { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Type { get; set; } = "System"; // "ScheduleChange", "NewGrade", "RequestApproved", "System"
    public bool IsRead { get; set; } = false;

    public Notification() { }

    public Notification(Guid? userId, string title, string content, string type = "System", UserRole? targetRole = null)
    {
        UserId = userId;
        Title = title;
        Content = content;
        Type = type;
        TargetRole = targetRole;
    }
}

public class Announcement : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = "Academic"; // "Academic", "Exam", "Events", "General"
    public string AuthorName { get; set; } = "Phòng Đào Tạo";
    public bool IsPinned { get; set; } = false;

    public Announcement() { }

    public Announcement(string title, string content, string category = "Academic", string authorName = "Phòng Đào Tạo", bool isPinned = false)
    {
        Title = title;
        Content = content;
        Category = category;
        AuthorName = authorName;
        IsPinned = isPinned;
    }
}
