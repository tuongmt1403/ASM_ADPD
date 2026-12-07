using System.Collections.Concurrent;
using StudentManagement.Factories;
using StudentManagement.Models.DTOs.Auth;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.User;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;
using StudentManagement.Security;

namespace StudentManagement.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserFactory _userFactory;
    private readonly IPasswordHasher _passwordHasher;

    // In-memory role store to support dynamic role creation by Admin
    private static readonly ConcurrentDictionary<string, RoleDto> _roles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Admin"] = new RoleDto
        {
            Name = "Admin",
            Description = "Full system administration access",
            Permissions = ["users.manage", "roles.manage", "courses.manage", "enrollments.manage"]
        },
        ["Instructor"] = new RoleDto
        {
            Name = "Instructor",
            Description = "Faculty member managing courses and student grades",
            Permissions = ["courses.view", "enrollments.grade", "students.view"]
        },
        ["Student"] = new RoleDto
        {
            Name = "Student",
            Description = "University student accessing enrolled courses and grades",
            Permissions = ["courses.view", "enrollments.view_self", "profile.view_self"]
        }
    };

    public UserService(
        IUserRepository userRepository,
        IUserFactory userFactory,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _userFactory = userFactory;
        _passwordHasher = passwordHasher;
    }

    public async Task<ApiResponse<IReadOnlyList<UserDto>>> GetAllUsersAsync()
    {
        var users = await _userRepository.GetAllAsync();
        var dtos = users.Select(_userFactory.ToDto).ToList();
        return ApiResponse<IReadOnlyList<UserDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<UserDto>> GetUserByIdAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return ApiResponse<UserDto>.Fail("User not found.");
        }

        return ApiResponse<UserDto>.Ok(_userFactory.ToDto(user));
    }

    public async Task<ApiResponse<IReadOnlyList<UserDto>>> GetUsersByRoleAsync(UserRole role)
    {
        var users = await _userRepository.GetByRoleAsync(role);
        var dtos = users.Select(_userFactory.ToDto).ToList();
        return ApiResponse<IReadOnlyList<UserDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<UserDto>> CreateUserAsync(CreateUserDto dto)
    {
        if (dto == null)
            return ApiResponse<UserDto>.Fail("User data is required.");

        var existingUser = await _userRepository.GetByEmailAsync(dto.Email);
        if (existingUser != null)
        {
            return ApiResponse<UserDto>.Fail($"User with email '{dto.Email}' already exists.");
        }

        if (dto.Role == UserRole.Student && !string.IsNullOrWhiteSpace(dto.StudentCode))
        {
            var existingStudent = await _userRepository.GetByStudentCodeAsync(dto.StudentCode);
            if (existingStudent != null)
            {
                return ApiResponse<UserDto>.Fail($"Student code '{dto.StudentCode}' already exists.");
            }
        }

        string passwordHash = _passwordHasher.HashPassword(dto.Password);
        var user = _userFactory.CreateUser(dto, passwordHash);

        await _userRepository.AddAsync(user);
        return ApiResponse<UserDto>.Ok(_userFactory.ToDto(user), "User created successfully.");
    }

    public async Task<ApiResponse<UserDto>> UpdateUserAsync(Guid id, UpdateUserDto dto)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return ApiResponse<UserDto>.Fail("User not found.");
        }

        if (!string.IsNullOrWhiteSpace(dto.FullName))
            user.FullName = dto.FullName.Trim();

        if (dto.PhoneNumber != null)
            user.PhoneNumber = dto.PhoneNumber.Trim();

        if (dto.IsActive.HasValue)
            user.IsActive = dto.IsActive.Value;

        switch (user)
        {
            case StudentUser student:
                if (!string.IsNullOrWhiteSpace(dto.Major)) student.Major = dto.Major.Trim();
                if (!string.IsNullOrWhiteSpace(dto.AcademicYear)) student.AcademicYear = dto.AcademicYear.Trim();
                if (dto.GPA.HasValue) student.GPA = dto.GPA.Value;
                break;

            case InstructorUser instructor:
                if (!string.IsNullOrWhiteSpace(dto.Faculty)) instructor.Faculty = dto.Faculty.Trim();
                if (!string.IsNullOrWhiteSpace(dto.AcademicDegree)) instructor.AcademicDegree = dto.AcademicDegree.Trim();
                break;

            case AdminUser admin:
                if (!string.IsNullOrWhiteSpace(dto.Department)) admin.Department = dto.Department.Trim();
                break;
        }

        await _userRepository.UpdateAsync(user);
        return ApiResponse<UserDto>.Ok(_userFactory.ToDto(user), "User updated successfully.");
    }

    public async Task<ApiResponse<bool>> DeleteUserAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return ApiResponse<bool>.Fail("User not found.");
        }

        // Prevent deleting the main admin
        if (user.Email.Equals("admin@gmail.com", StringComparison.OrdinalIgnoreCase))
        {
            return ApiResponse<bool>.Fail("Default super administrator account cannot be deleted.");
        }

        var deleted = await _userRepository.DeleteAsync(id);
        return ApiResponse<bool>.Ok(deleted, "User deleted successfully.");
    }

    public Task<ApiResponse<IReadOnlyList<RoleDto>>> GetAllRolesAsync()
    {
        IReadOnlyList<RoleDto> list = _roles.Values.OrderBy(r => r.Name).ToList();
        return Task.FromResult(ApiResponse<IReadOnlyList<RoleDto>>.Ok(list));
    }

    public Task<ApiResponse<RoleDto>> CreateRoleAsync(CreateRoleDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return Task.FromResult(ApiResponse<RoleDto>.Fail("Role name is required."));
        }

        var trimmedName = dto.Name.Trim();
        if (_roles.ContainsKey(trimmedName))
        {
            return Task.FromResult(ApiResponse<RoleDto>.Fail($"Role '{trimmedName}' already exists."));
        }

        var newRole = new RoleDto
        {
            Name = trimmedName,
            Description = dto.Description,
            Permissions = dto.Permissions ?? []
        };

        _roles[trimmedName] = newRole;
        return Task.FromResult(ApiResponse<RoleDto>.Ok(newRole, $"Role '{trimmedName}' created successfully."));
    }

    public async Task<ApiResponse<bool>> SetUserActiveStatusAsync(Guid id, bool isActive)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null) return ApiResponse<bool>.Fail("User not found.");

        if (user.Email.Equals("admin@gmail.com", StringComparison.OrdinalIgnoreCase) && !isActive)
        {
            return ApiResponse<bool>.Fail("Không thể khóa tài khoản quản trị viên mặc định.");
        }

        user.IsActive = isActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);
        return ApiResponse<bool>.Ok(true, $"Tài khoản đã {(isActive ? "mở khóa" : "bị khóa")} thành công.");
    }

    public async Task<ApiResponse<bool>> UpdateStudentStatusAsync(Guid id, string studyStatus)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user is not StudentUser student) return ApiResponse<bool>.Fail("Sinh viên không tồn tại.");

        student.StudyStatus = studyStatus;
        student.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(student);
        return ApiResponse<bool>.Ok(true, $"Đã cập nhật trạng thái học tập của sinh viên thành '{studyStatus}'.");
    }

    public async Task<ApiResponse<bool>> ResetPasswordAsync(Guid id, string newPassword = "123456")
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null) return ApiResponse<bool>.Fail("User not found.");

        user.PasswordHash = _passwordHasher.HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);
        return ApiResponse<bool>.Ok(true, $"Đã cấp lại mật khẩu mặc định ({newPassword}) cho người dùng.");
    }

    public async Task<ApiResponse<StudentManagement.Models.DTOs.Academic.PagedResult<UserDto>>> GetStudentsPagedAsync(
        string? search, string? major, string? status, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var allUsers = await _userRepository.GetByRoleAsync(UserRole.Student);
        var query = allUsers.OfType<StudentUser>().AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(u => 
                u.FullName.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                u.StudentCode.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(s, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(major) && !major.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(u => u.Major.Contains(major, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(u => string.Equals(u.StudyStatus, status, StringComparison.OrdinalIgnoreCase));
        }

        var totalCount = query.Count();
        var items = query
            .OrderBy(u => u.StudentCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(_userFactory.ToDto)
            .ToList();

        var result = new StudentManagement.Models.DTOs.Academic.PagedResult<UserDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };

        return ApiResponse<StudentManagement.Models.DTOs.Academic.PagedResult<UserDto>>.Ok(result);
    }

    public async Task<ApiResponse<int>> ImportStudentsBatchAsync(BatchImportStudentsDto dto)
    {
        if (dto == null || dto.Students == null || dto.Students.Count == 0)
        {
            return ApiResponse<int>.Fail("Không có dữ liệu sinh viên để nhập.");
        }

        int count = 0;
        foreach (var item in dto.Students)
        {
            if (string.IsNullOrWhiteSpace(item.Email) || string.IsNullOrWhiteSpace(item.FullName)) continue;

            var existing = await _userRepository.GetByEmailAsync(item.Email);
            if (existing != null) continue;

            var createDto = new CreateUserDto
            {
                Email = item.Email,
                FullName = item.FullName,
                Password = "123456",
                Role = UserRole.Student,
                Major = item.Major ?? "Software Engineering",
                AdminClass = item.AdminClass ?? "SE1801",
                PhoneNumber = item.PhoneNumber,
                StudyStatus = "Active"
            };

            var hash = _passwordHasher.HashPassword("123456");
            var user = _userFactory.CreateUser(createDto, hash);
            await _userRepository.AddAsync(user);
            count++;
        }

        return ApiResponse<int>.Ok(count, $"Đã nhập thành công {count} sinh viên vào hệ thống.");
    }
}
