using StudentManagement.Models.DTOs.Auth;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.User;
using StudentManagement.Models.Enums;

namespace StudentManagement.Services;

public interface IUserService
{
    Task<ApiResponse<IReadOnlyList<UserDto>>> GetAllUsersAsync();
    Task<ApiResponse<UserDto>> GetUserByIdAsync(Guid id);
    Task<ApiResponse<IReadOnlyList<UserDto>>> GetUsersByRoleAsync(UserRole role);
    Task<ApiResponse<UserDto>> CreateUserAsync(CreateUserDto dto);
    Task<ApiResponse<UserDto>> UpdateUserAsync(Guid id, UpdateUserDto dto);
    Task<ApiResponse<bool>> DeleteUserAsync(Guid id);

    // Enhanced user & student management
    Task<ApiResponse<bool>> SetUserActiveStatusAsync(Guid id, bool isActive);
    Task<ApiResponse<bool>> UpdateStudentStatusAsync(Guid id, string studyStatus);
    Task<ApiResponse<bool>> ResetPasswordAsync(Guid id, string newPassword = "123456");
    Task<ApiResponse<StudentManagement.Models.DTOs.Academic.PagedResult<UserDto>>> GetStudentsPagedAsync(string? search, string? major, string? status, int page, int pageSize);
    Task<ApiResponse<int>> ImportStudentsBatchAsync(BatchImportStudentsDto dto);

    // Role management
    Task<ApiResponse<IReadOnlyList<RoleDto>>> GetAllRolesAsync();
    Task<ApiResponse<RoleDto>> CreateRoleAsync(CreateRoleDto dto);
}
