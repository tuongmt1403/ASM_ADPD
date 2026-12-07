using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.Course;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;

namespace StudentManagement.Services;

public class CourseService : ICourseService
{
    private readonly ICourseRepository _courseRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;

    public CourseService(
        ICourseRepository courseRepository,
        IUserRepository userRepository,
        IEnrollmentRepository enrollmentRepository)
    {
        _courseRepository = courseRepository;
        _userRepository = userRepository;
        _enrollmentRepository = enrollmentRepository;
    }

    public async Task<ApiResponse<IReadOnlyList<CourseDto>>> GetAllCoursesAsync()
    {
        var courses = await _courseRepository.GetAllAsync();
        var dtos = new List<CourseDto>();

        foreach (var c in courses)
        {
            var count = await _enrollmentRepository.GetEnrolledCountAsync(c.Id);
            dtos.Add(MapToDto(c, count));
        }

        return ApiResponse<IReadOnlyList<CourseDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<CourseDto>> GetCourseByIdAsync(Guid id)
    {
        var course = await _courseRepository.GetByIdAsync(id);
        if (course == null)
        {
            return ApiResponse<CourseDto>.Fail("Course not found.");
        }

        var count = await _enrollmentRepository.GetEnrolledCountAsync(course.Id);
        return ApiResponse<CourseDto>.Ok(MapToDto(course, count));
    }

    public async Task<ApiResponse<IReadOnlyList<CourseDto>>> GetCoursesByInstructorAsync(Guid instructorId)
    {
        var courses = await _courseRepository.GetByInstructorIdAsync(instructorId);
        var dtos = new List<CourseDto>();

        foreach (var c in courses)
        {
            var count = await _enrollmentRepository.GetEnrolledCountAsync(c.Id);
            dtos.Add(MapToDto(c, count));
        }

        return ApiResponse<IReadOnlyList<CourseDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<CourseDto>> CreateCourseAsync(CreateCourseDto dto)
    {
        if (dto == null)
            return ApiResponse<CourseDto>.Fail("Course data is required.");

        var existingCourse = await _courseRepository.GetByCourseCodeAsync(dto.CourseCode);
        if (existingCourse != null)
        {
            return ApiResponse<CourseDto>.Fail($"Course code '{dto.CourseCode}' already exists.");
        }

        string? instructorName = null;
        if (dto.InstructorId.HasValue)
        {
            var instructor = await _userRepository.GetByIdAsync(dto.InstructorId.Value);
            if (instructor == null || instructor.Role != UserRole.Instructor)
            {
                return ApiResponse<CourseDto>.Fail("Assigned instructor was not found or is not an Instructor.");
            }
            instructorName = instructor.FullName;
        }

        var course = new Course
        {
            CourseCode = dto.CourseCode.Trim().ToUpperInvariant(),
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            Credits = dto.Credits,
            MaxCapacity = dto.MaxCapacity,
            InstructorId = dto.InstructorId,
            InstructorName = instructorName,
            Semester = dto.Semester?.Trim() ?? "Semester 1 - 2026",
            RecommendedSemester = dto.RecommendedSemester > 0 ? dto.RecommendedSemester : 1,
            MajorCode = string.IsNullOrWhiteSpace(dto.MajorCode) ? "ALL" : dto.MajorCode.Trim(),
            PrerequisiteCodes = dto.PrerequisiteCodes ?? new(),
            IsOpenForEnrollment = true
        };

        await _courseRepository.AddAsync(course);
        return ApiResponse<CourseDto>.Ok(MapToDto(course, 0), "Course created successfully.");
    }

    public async Task<ApiResponse<CourseDto>> UpdateCourseAsync(Guid id, UpdateCourseDto dto)
    {
        var course = await _courseRepository.GetByIdAsync(id);
        if (course == null)
        {
            return ApiResponse<CourseDto>.Fail("Course not found.");
        }

        if (!string.IsNullOrWhiteSpace(dto.Title))
            course.Title = dto.Title.Trim();

        if (dto.Description != null)
            course.Description = dto.Description.Trim();

        if (dto.Credits.HasValue)
            course.Credits = dto.Credits.Value;

        if (dto.MaxCapacity.HasValue)
            course.MaxCapacity = dto.MaxCapacity.Value;

        if (!string.IsNullOrWhiteSpace(dto.Semester))
            course.Semester = dto.Semester.Trim();

        if (dto.IsOpenForEnrollment.HasValue)
            course.IsOpenForEnrollment = dto.IsOpenForEnrollment.Value;

        if (dto.RecommendedSemester.HasValue)
            course.RecommendedSemester = dto.RecommendedSemester.Value;

        if (!string.IsNullOrWhiteSpace(dto.MajorCode))
            course.MajorCode = dto.MajorCode.Trim();

        if (dto.PrerequisiteCodes != null)
            course.PrerequisiteCodes = dto.PrerequisiteCodes;

        if (dto.InstructorId.HasValue)
        {
            var instructor = await _userRepository.GetByIdAsync(dto.InstructorId.Value);
            if (instructor == null || instructor.Role != UserRole.Instructor)
            {
                return ApiResponse<CourseDto>.Fail("Assigned instructor was not found or is not an Instructor.");
            }
            course.InstructorId = instructor.Id;
            course.InstructorName = instructor.FullName;
        }

        await _courseRepository.UpdateAsync(course);
        var count = await _enrollmentRepository.GetEnrolledCountAsync(course.Id);
        return ApiResponse<CourseDto>.Ok(MapToDto(course, count), "Course updated successfully.");
    }

    public async Task<ApiResponse<bool>> DeleteCourseAsync(Guid id)
    {
        var course = await _courseRepository.GetByIdAsync(id);
        if (course == null)
        {
            return ApiResponse<bool>.Fail("Course not found.");
        }

        var enrolledCount = await _enrollmentRepository.GetEnrolledCountAsync(id);
        if (enrolledCount > 0)
        {
            return ApiResponse<bool>.Fail($"Cannot delete course '{course.CourseCode}' because it has {enrolledCount} active enrolled students.");
        }

        var deleted = await _courseRepository.DeleteAsync(id);
        return ApiResponse<bool>.Ok(deleted, "Course deleted successfully.");
    }

    private static CourseDto MapToDto(Course course, int enrolledCount)
    {
        return new CourseDto
        {
            Id = course.Id,
            CourseCode = course.CourseCode,
            Title = course.Title,
            Description = course.Description,
            Credits = course.Credits,
            MaxCapacity = course.MaxCapacity,
            EnrolledCount = enrolledCount,
            InstructorId = course.InstructorId,
            InstructorName = course.InstructorName,
            Semester = course.Semester,
            IsOpenForEnrollment = course.IsOpenForEnrollment,
            RecommendedSemester = course.RecommendedSemester,
            MajorCode = course.MajorCode,
            PrerequisiteCodes = course.PrerequisiteCodes ?? new(),
            CreatedAt = course.CreatedAt
        };
    }
}
