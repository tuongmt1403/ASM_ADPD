using StudentManagement.Models.Entities;

namespace StudentManagement.Repositories;

public class CourseRepository : Repository<Course>, ICourseRepository
{
    public Task<Course?> GetByCourseCodeAsync(string courseCode)
    {
        if (string.IsNullOrWhiteSpace(courseCode)) return Task.FromResult<Course?>(null);

        var course = _storage.Values.FirstOrDefault(c =>
            string.Equals(c.CourseCode, courseCode.Trim(), StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(course);
    }

    public Task<IReadOnlyList<Course>> GetByInstructorIdAsync(Guid instructorId)
    {
        IReadOnlyList<Course> courses = _storage.Values
            .Where(c => c.InstructorId == instructorId)
            .OrderBy(c => c.CourseCode)
            .ToList();

        return Task.FromResult(courses);
    }
}
