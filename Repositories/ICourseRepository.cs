using StudentManagement.Models.Entities;

namespace StudentManagement.Repositories;

public interface ICourseRepository : IRepository<Course>
{
    Task<Course?> GetByCourseCodeAsync(string courseCode);
    Task<IReadOnlyList<Course>> GetByInstructorIdAsync(Guid instructorId);
}
