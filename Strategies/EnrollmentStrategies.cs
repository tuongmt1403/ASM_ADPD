using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;

namespace StudentManagement.Strategies;

/// <summary>
/// Strategy 1: Validates that the user is an active student.
/// </summary>
public class StudentEligibilityStrategy : IEnrollmentRuleStrategy
{
    public string RuleName => "Student Eligibility Check";

    public Task<EnrollmentValidationResult> ValidateAsync(User student, Course course)
    {
        if (student.Role != UserRole.Student)
        {
            return Task.FromResult(new EnrollmentValidationResult(false, $"User '{student.FullName}' is not a Student (Role: {student.Role})."));
        }

        if (!student.IsActive)
        {
            return Task.FromResult(new EnrollmentValidationResult(false, $"Student '{student.FullName}' account is currently deactivated."));
        }

        if (student is StudentUser stu && !string.Equals(stu.StudyStatus, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new EnrollmentValidationResult(false, $"Sinh viên '{student.FullName}' hiện đang ở trạng thái '{stu.StudyStatus}' (không phải Đang học)."));
        }

        return Task.FromResult(new EnrollmentValidationResult(true));
    }
}

/// <summary>
/// Strategy 5: Validates prerequisite courses completion.
/// </summary>
public class PrerequisiteStrategy : IEnrollmentRuleStrategy
{
    private readonly IEnrollmentRepository _enrollmentRepository;

    public PrerequisiteStrategy(IEnrollmentRepository enrollmentRepository)
    {
        _enrollmentRepository = enrollmentRepository;
    }

    public string RuleName => "Prerequisite Courses Check";

    public async Task<EnrollmentValidationResult> ValidateAsync(User student, Course course)
    {
        if (course.PrerequisiteCodes == null || course.PrerequisiteCodes.Count == 0)
        {
            return new EnrollmentValidationResult(true);
        }

        var studentEnrollments = await _enrollmentRepository.GetByStudentIdAsync(student.Id);

        foreach (var prereqCode in course.PrerequisiteCodes)
        {
            if (string.IsNullOrWhiteSpace(prereqCode)) continue;

            // Check if student has passed this prerequisite course
            var passed = studentEnrollments.Any(e => 
                string.Equals(e.CourseCode, prereqCode.Trim(), StringComparison.OrdinalIgnoreCase) &&
                (e.Grade >= 5.0 || (e.TotalScore >= 40.0 && e.LetterGrade != "Fail") || e.Status == EnrollmentStatus.Completed));

            if (!passed)
            {
                return new EnrollmentValidationResult(false, 
                    $"Sinh viên chưa hoàn thành môn học tiên quyết bắt buộc: '{prereqCode}' để đăng ký môn '{course.CourseCode}'.");
            }
        }

        return new EnrollmentValidationResult(true);
    }
}

/// <summary>
/// Strategy 2: Validates course status and availability.
/// </summary>
public class CourseAvailabilityStrategy : IEnrollmentRuleStrategy
{
    public string RuleName => "Course Availability Check";

    public Task<EnrollmentValidationResult> ValidateAsync(User student, Course course)
    {
        if (!course.IsOpenForEnrollment)
        {
            return Task.FromResult(new EnrollmentValidationResult(false, $"Course '{course.CourseCode} - {course.Title}' is closed for enrollment."));
        }

        return Task.FromResult(new EnrollmentValidationResult(true));
    }
}

/// <summary>
/// Strategy 3: Validates that course capacity has not been exceeded.
/// </summary>
public class CourseCapacityStrategy : IEnrollmentRuleStrategy
{
    private readonly IEnrollmentRepository _enrollmentRepository;

    public CourseCapacityStrategy(IEnrollmentRepository enrollmentRepository)
    {
        _enrollmentRepository = enrollmentRepository;
    }

    public string RuleName => "Course Capacity Check";

    public async Task<EnrollmentValidationResult> ValidateAsync(User student, Course course)
    {
        var currentCount = await _enrollmentRepository.GetEnrolledCountAsync(course.Id);
        if (currentCount >= course.MaxCapacity)
        {
            return new EnrollmentValidationResult(false, 
                $"Course '{course.CourseCode}' is full. Current capacity: {currentCount}/{course.MaxCapacity}.");
        }

        return new EnrollmentValidationResult(true);
    }
}

/// <summary>
/// Strategy 4: Prevents duplicate active enrollment.
/// </summary>
public class DuplicateEnrollmentStrategy : IEnrollmentRuleStrategy
{
    private readonly IEnrollmentRepository _enrollmentRepository;

    public DuplicateEnrollmentStrategy(IEnrollmentRepository enrollmentRepository)
    {
        _enrollmentRepository = enrollmentRepository;
    }

    public string RuleName => "Duplicate Enrollment Check";

    public async Task<EnrollmentValidationResult> ValidateAsync(User student, Course course)
    {
        var existing = await _enrollmentRepository.GetByStudentAndCourseAsync(student.Id, course.Id);
        if (existing != null)
        {
            return new EnrollmentValidationResult(false, 
                $"Student '{student.FullName}' is already enrolled in course '{course.CourseCode}'.");
        }

        return new EnrollmentValidationResult(true);
    }
}

/// <summary>
/// Strategy Context / Coordinator: Executes all configured strategies.
/// </summary>
public interface IEnrollmentValidator
{
    Task<EnrollmentValidationResult> ValidateAllAsync(User student, Course course);
}

public class EnrollmentValidator : IEnrollmentValidator
{
    private readonly IEnumerable<IEnrollmentRuleStrategy> _strategies;

    public EnrollmentValidator(IEnumerable<IEnrollmentRuleStrategy> strategies)
    {
        _strategies = strategies;
    }

    public async Task<EnrollmentValidationResult> ValidateAllAsync(User student, Course course)
    {
        foreach (var strategy in _strategies)
        {
            var result = await strategy.ValidateAsync(student, course);
            if (!result.IsValid)
            {
                return result; // First failing strategy
            }
        }

        return new EnrollmentValidationResult(true);
    }
}
