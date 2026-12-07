using StudentManagement.Models.DTOs.Auth;
using StudentManagement.Models.DTOs.Common;

namespace StudentManagement.Services;

public interface IAuthService
{
    Task<ApiResponse<LoginResponseDto>> LoginAsync(LoginRequestDto dto);
    Task<ApiResponse<UserDto>> RegisterAsync(RegisterRequestDto dto);
    Task<ApiResponse<bool>> ChangePasswordAsync(Guid userId, ChangePasswordDto dto);
    Task<ApiResponse<UserDto>> UpdateProfileAsync(Guid userId, UpdateProfileDto dto);
}
