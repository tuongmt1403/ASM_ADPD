using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;

namespace StudentManagement.Repositories;

public class EnrollmentRepository : Repository<Enrollment>, IEnrollmentRepository
{
    public Task<IReadOnlyList<Enrollment>> GetByStudentIdAsync(Guid studentId)
    {
        IReadOnlyList<Enrollment> list = _storage.Values
            .Where(e => e.StudentId == studentId)
            .OrderByDescending(e => e.EnrolledAt)
            .ToList();

        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<Enrollment>> GetByCourseIdAsync(Guid courseId)
    {
        IReadOnlyList<Enrollment> list = _storage.Values
            .Where(e => e.CourseId == courseId)
            .OrderBy(e => e.StudentName)
            .ToList();

        return Task.FromResult(list);
    }

    public Task<Enrollment?> GetByStudentAndCourseAsync(Guid studentId, Guid courseId)
    {
        var enrollment = _storage.Values.FirstOrDefault(e =>
            e.StudentId == studentId && e.CourseId == courseId && e.Status != EnrollmentStatus.Dropped);

        return Task.FromResult(enrollment);
    }

    public Task<int> GetEnrolledCountAsync(Guid courseId)
    {
        var count = _storage.Values.Count(e =>
            e.CourseId == courseId && e.Status != EnrollmentStatus.Dropped);

        return Task.FromResult(count);
    }
}
