using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.Enrollment;

namespace StudentManagement.Services;

public interface IEnrollmentService
{
    Task<ApiResponse<EnrollmentDto>> EnrollStudentAsync(EnrollStudentDto dto);
    Task<ApiResponse<IReadOnlyList<EnrollmentDto>>> GetAllEnrollmentsAsync();
    Task<ApiResponse<IReadOnlyList<EnrollmentDto>>> GetEnrollmentsByStudentAsync(Guid studentId);
    Task<ApiResponse<IReadOnlyList<EnrollmentDto>>> GetEnrollmentsByCourseAsync(Guid courseId);
    Task<ApiResponse<IReadOnlyList<EnrollmentDto>>> GetEnrollmentsBySectionAsync(Guid sectionId);
    Task<ApiResponse<EnrollmentDto>> UpdateGradeAsync(Guid enrollmentId, UpdateEnrollmentGradeDto dto);
    Task<ApiResponse<bool>> LockGradesAsync(Guid enrollmentId, bool isLocked);
    Task<ApiResponse<bool>> DropEnrollmentAsync(Guid enrollmentId);
}
