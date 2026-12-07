using StudentManagement.Models.Entities;

namespace StudentManagement.Repositories;

public interface IEnrollmentRepository : IRepository<Enrollment>
{
    Task<IReadOnlyList<Enrollment>> GetByStudentIdAsync(Guid studentId);
    Task<IReadOnlyList<Enrollment>> GetByCourseIdAsync(Guid courseId);
    Task<Enrollment?> GetByStudentAndCourseAsync(Guid studentId, Guid courseId);
    Task<int> GetEnrolledCountAsync(Guid courseId);
}
