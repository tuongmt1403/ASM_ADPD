using StudentManagement.Models.Entities;

namespace StudentManagement.Repositories;

// 1. Exam Schedule Repository
public interface IExamScheduleRepository : IRepository<ExamSchedule>
{
    Task<IReadOnlyList<ExamSchedule>> GetByCourseIdAsync(Guid courseId);
    Task<IReadOnlyList<ExamSchedule>> GetByProctorIdAsync(Guid proctorId);
}

public class ExamScheduleRepository : Repository<ExamSchedule>, IExamScheduleRepository
{
    public Task<IReadOnlyList<ExamSchedule>> GetByCourseIdAsync(Guid courseId)
    {
        IReadOnlyList<ExamSchedule> list = _storage.Values
            .Where(e => e.CourseId == courseId)
            .OrderBy(e => e.ExamDate)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<ExamSchedule>> GetByProctorIdAsync(Guid proctorId)
    {
        IReadOnlyList<ExamSchedule> list = _storage.Values
            .Where(e => e.ProctorId == proctorId)
            .OrderBy(e => e.ExamDate)
            .ToList();
        return Task.FromResult(list);
    }
}

// 2. Tuition Fee Repository
public interface ITuitionFeeRepository : IRepository<TuitionFee>
{
    Task<IReadOnlyList<TuitionFee>> GetByStudentIdAsync(Guid studentId);
}

public class TuitionFeeRepository : Repository<TuitionFee>, ITuitionFeeRepository
{
    public Task<IReadOnlyList<TuitionFee>> GetByStudentIdAsync(Guid studentId)
    {
        IReadOnlyList<TuitionFee> list = _storage.Values
            .Where(t => t.StudentId == studentId)
            .OrderByDescending(t => t.DueDate)
            .ToList();
        return Task.FromResult(list);
    }
}

// 3. Course Material Repository
public interface ICourseMaterialRepository : IRepository<CourseMaterial>
{
    Task<IReadOnlyList<CourseMaterial>> GetByCourseIdAsync(Guid courseId);
}

public class CourseMaterialRepository : Repository<CourseMaterial>, ICourseMaterialRepository
{
    public Task<IReadOnlyList<CourseMaterial>> GetByCourseIdAsync(Guid courseId)
    {
        IReadOnlyList<CourseMaterial> list = _storage.Values
            .Where(m => m.CourseId == courseId)
            .OrderByDescending(m => m.CreatedAt)
            .ToList();
        return Task.FromResult(list);
    }
}

// 4. Conduct Score Repository
public interface IConductScoreRepository : IRepository<ConductScore>
{
    Task<IReadOnlyList<ConductScore>> GetByStudentIdAsync(Guid studentId);
    Task<ConductScore?> GetByStudentAndSemesterAsync(Guid studentId, string semester);
}

public class ConductScoreRepository : Repository<ConductScore>, IConductScoreRepository
{
    public Task<IReadOnlyList<ConductScore>> GetByStudentIdAsync(Guid studentId)
    {
        IReadOnlyList<ConductScore> list = _storage.Values
            .Where(c => c.StudentId == studentId)
            .OrderByDescending(c => c.CreatedAt)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<ConductScore?> GetByStudentAndSemesterAsync(Guid studentId, string semester)
    {
        var item = _storage.Values.FirstOrDefault(c =>
            c.StudentId == studentId &&
            c.Semester.Equals(semester, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(item);
    }
}
