using StudentManagement.Models.Entities;

namespace StudentManagement.Repositories;

// 1. Major Repository
public interface IMajorRepository : IRepository<Major>
{
    Task<Major?> GetByCodeAsync(string code);
}

public class MajorRepository : Repository<Major>, IMajorRepository
{
    public Task<Major?> GetByCodeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return Task.FromResult<Major?>(null);
        var major = _storage.Values.FirstOrDefault(m => string.Equals(m.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(major);
    }
}

// 2. Class Section Repository
public interface IClassSectionRepository : IRepository<ClassSection>
{
    Task<IReadOnlyList<ClassSection>> GetByCourseIdAsync(Guid courseId);
    Task<IReadOnlyList<ClassSection>> GetByInstructorIdAsync(Guid instructorId);
    Task<ClassSection?> GetBySectionCodeAsync(string sectionCode);
}

public class ClassSectionRepository : Repository<ClassSection>, IClassSectionRepository
{
    public Task<IReadOnlyList<ClassSection>> GetByCourseIdAsync(Guid courseId)
    {
        IReadOnlyList<ClassSection> list = _storage.Values.Where(s => s.CourseId == courseId).ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<ClassSection>> GetByInstructorIdAsync(Guid instructorId)
    {
        IReadOnlyList<ClassSection> list = _storage.Values.Where(s => s.InstructorId == instructorId).ToList();
        return Task.FromResult(list);
    }

    public Task<ClassSection?> GetBySectionCodeAsync(string sectionCode)
    {
        if (string.IsNullOrWhiteSpace(sectionCode)) return Task.FromResult<ClassSection?>(null);
        var sec = _storage.Values.FirstOrDefault(s => string.Equals(s.SectionCode, sectionCode.Trim(), StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(sec);
    }
}

// 3. Attendance Repositories
public interface IAttendanceRepository
{
    Task<AttendanceSession> CreateSessionAsync(AttendanceSession session);
    Task<AttendanceSession?> GetSessionByIdAsync(Guid sessionId);
    Task<IReadOnlyList<AttendanceSession>> GetSessionsBySectionAsync(Guid sectionId);
    Task SaveRecordsAsync(Guid sessionId, IEnumerable<AttendanceRecord> records);
    Task<IReadOnlyList<AttendanceRecord>> GetRecordsBySessionAsync(Guid sessionId);
    Task<IReadOnlyList<AttendanceRecord>> GetRecordsByStudentAsync(Guid studentId);
    Task<IReadOnlyList<AttendanceRecord>> GetRecordsBySectionAsync(Guid sectionId);
    Task<bool> DeleteSessionAsync(Guid sessionId);
}

public class AttendanceRepository : IAttendanceRepository
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, AttendanceSession> _sessions = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, AttendanceRecord> _records = new();

    public Task<AttendanceSession> CreateSessionAsync(AttendanceSession session)
    {
        _sessions[session.Id] = session;
        return Task.FromResult(session);
    }

    public Task<AttendanceSession?> GetSessionByIdAsync(Guid sessionId)
    {
        _sessions.TryGetValue(sessionId, out var session);
        return Task.FromResult(session);
    }

    public Task<IReadOnlyList<AttendanceSession>> GetSessionsBySectionAsync(Guid sectionId)
    {
        IReadOnlyList<AttendanceSession> list = _sessions.Values
            .Where(s => s.SectionId == sectionId)
            .OrderBy(s => s.Date)
            .ToList();
        return Task.FromResult(list);
    }

    public Task SaveRecordsAsync(Guid sessionId, IEnumerable<AttendanceRecord> records)
    {
        foreach (var r in records)
        {
            // Update or add
            var existing = _records.Values.FirstOrDefault(x => x.SessionId == sessionId && x.StudentId == r.StudentId);
            if (existing != null)
            {
                existing.Status = r.Status;
                existing.Remarks = r.Remarks;
                existing.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _records[r.Id] = r;
            }
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AttendanceRecord>> GetRecordsBySessionAsync(Guid sessionId)
    {
        IReadOnlyList<AttendanceRecord> list = _records.Values.Where(r => r.SessionId == sessionId).ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<AttendanceRecord>> GetRecordsByStudentAsync(Guid studentId)
    {
        IReadOnlyList<AttendanceRecord> list = _records.Values.Where(r => r.StudentId == studentId).ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<AttendanceRecord>> GetRecordsBySectionAsync(Guid sectionId)
    {
        IReadOnlyList<AttendanceRecord> list = _records.Values.Where(r => r.SectionId == sectionId).ToList();
        return Task.FromResult(list);
    }

    public Task<bool> DeleteSessionAsync(Guid sessionId)
    {
        var removed = _sessions.TryRemove(sessionId, out _);
        if (removed)
        {
            var recordIds = _records.Values.Where(r => r.SessionId == sessionId).Select(r => r.Id).ToList();
            foreach (var rid in recordIds)
            {
                _records.TryRemove(rid, out _);
            }
        }
        return Task.FromResult(removed);
    }
}

// 4. Student Request Repository
public interface IStudentRequestRepository : IRepository<StudentRequest>
{
    Task<IReadOnlyList<StudentRequest>> GetByStudentIdAsync(Guid studentId);
    Task<IReadOnlyList<StudentRequest>> GetByStatusAsync(string status);
}

public class StudentRequestRepository : Repository<StudentRequest>, IStudentRequestRepository
{
    public Task<IReadOnlyList<StudentRequest>> GetByStudentIdAsync(Guid studentId)
    {
        IReadOnlyList<StudentRequest> list = _storage.Values
            .Where(r => r.StudentId == studentId)
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<StudentRequest>> GetByStatusAsync(string status)
    {
        IReadOnlyList<StudentRequest> list = _storage.Values
            .Where(r => string.Equals(r.Status, status, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
        return Task.FromResult(list);
    }
}

// 5. Notifications & Announcements Repositories
public interface INotificationRepository : IRepository<Notification>
{
    Task<IReadOnlyList<Notification>> GetForUserAsync(Guid userId);
    Task MarkAsReadAsync(Guid notificationId);
}

public class NotificationRepository : Repository<Notification>, INotificationRepository
{
    public Task<IReadOnlyList<Notification>> GetForUserAsync(Guid userId)
    {
        IReadOnlyList<Notification> list = _storage.Values
            .Where(n => n.UserId == null || n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ToList();
        return Task.FromResult(list);
    }

    public Task MarkAsReadAsync(Guid notificationId)
    {
        if (_storage.TryGetValue(notificationId, out var n))
        {
            n.IsRead = true;
            n.UpdatedAt = DateTime.UtcNow;
        }
        return Task.CompletedTask;
    }
}

public interface IAnnouncementRepository : IRepository<Announcement>
{
    Task<IReadOnlyList<Announcement>> GetPinnedAndRecentAsync(int count = 10);
}

public class AnnouncementRepository : Repository<Announcement>, IAnnouncementRepository
{
    public Task<IReadOnlyList<Announcement>> GetPinnedAndRecentAsync(int count = 10)
    {
        IReadOnlyList<Announcement> list = _storage.Values
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.CreatedAt)
            .Take(count)
            .ToList();
        return Task.FromResult(list);
    }
}
