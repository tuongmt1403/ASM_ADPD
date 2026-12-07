using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.Course;

namespace StudentManagement.Services;

public interface ICourseService
{
    Task<ApiResponse<IReadOnlyList<CourseDto>>> GetAllCoursesAsync();
    Task<ApiResponse<CourseDto>> GetCourseByIdAsync(Guid id);
    Task<ApiResponse<IReadOnlyList<CourseDto>>> GetCoursesByInstructorAsync(Guid instructorId);
    Task<ApiResponse<CourseDto>> CreateCourseAsync(CreateCourseDto dto);
    Task<ApiResponse<CourseDto>> UpdateCourseAsync(Guid id, UpdateCourseDto dto);
    Task<ApiResponse<bool>> DeleteCourseAsync(Guid id);
}
