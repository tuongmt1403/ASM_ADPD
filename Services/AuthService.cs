using StudentManagement.Factories;
using StudentManagement.Models.DTOs.Auth;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Repositories;
using StudentManagement.Security;

namespace StudentManagement.Services;

/// <summary>
/// Service Layer: Authentication Service
/// Adheres to Single Responsibility (auth workflows) and Dependency Inversion (injected abstractions).
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IUserFactory _userFactory;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IUserFactory userFactory)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _userFactory = userFactory;
    }

    public async Task<ApiResponse<LoginResponseDto>> LoginAsync(LoginRequestDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
        {
            return ApiResponse<LoginResponseDto>.Fail("Email and password are required.");
        }

        var user = await _userRepository.GetByEmailAsync(dto.Email);
        if (user == null)
        {
            // Try lookup by StudentCode / Identifier
            user = await _userRepository.GetByStudentCodeAsync(dto.Email);
        }

        if (user == null)
        {
            return ApiResponse<LoginResponseDto>.Fail("Invalid email, student code or password.");
        }

        if (!user.IsActive)
        {
            return ApiResponse<LoginResponseDto>.Fail("Account is inactive or disabled. Please contact administrator.");
        }

        bool isPasswordValid = _passwordHasher.VerifyPassword(dto.Password, user.PasswordHash);
        if (!isPasswordValid)
        {
            return ApiResponse<LoginResponseDto>.Fail("Invalid email or password.");
        }

        var token = _tokenService.GenerateToken(user);
        var userDto = _userFactory.ToDto(user);

        var response = new LoginResponseDto
        {
            Token = token,
            TokenType = "Bearer",
            ExpiresInMinutes = 120,
            User = userDto
        };

        return ApiResponse<LoginResponseDto>.Ok(response, "Login successful.");
    }

    public async Task<ApiResponse<UserDto>> RegisterAsync(RegisterRequestDto dto)
    {
        if (dto == null)
        {
            return ApiResponse<UserDto>.Fail("Registration data is required.");
        }

        var existingUser = await _userRepository.GetByEmailAsync(dto.Email);
        if (existingUser != null)
        {
            return ApiResponse<UserDto>.Fail($"Email '{dto.Email}' is already registered.");
        }

        if (!string.IsNullOrWhiteSpace(dto.StudentCode))
        {
            var existingCode = await _userRepository.GetByStudentCodeAsync(dto.StudentCode);
            if (existingCode != null)
            {
                return ApiResponse<UserDto>.Fail($"Student code '{dto.StudentCode}' is already taken.");
            }
        }

        string passwordHash = _passwordHasher.HashPassword(dto.Password);
        var user = _userFactory.CreateUserFromRegister(dto, passwordHash);

        await _userRepository.AddAsync(user);
        var userDto = _userFactory.ToDto(user);

        return ApiResponse<UserDto>.Ok(userDto, "User registered successfully.");
    }

    public async Task<ApiResponse<bool>> ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.CurrentPassword) || string.IsNullOrWhiteSpace(dto.NewPassword))
        {
            return ApiResponse<bool>.Fail("Vui lòng cung cấp mật khẩu hiện tại và mật khẩu mới.");
        }

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            return ApiResponse<bool>.Fail("Người dùng không tồn tại.");
        }

        if (!_passwordHasher.VerifyPassword(dto.CurrentPassword, user.PasswordHash))
        {
            return ApiResponse<bool>.Fail("Mật khẩu hiện tại không chính xác.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(dto.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);

        return ApiResponse<bool>.Ok(true, "Đổi mật khẩu thành công.");
    }

    public async Task<ApiResponse<UserDto>> UpdateProfileAsync(Guid userId, UpdateProfileDto dto)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            return ApiResponse<UserDto>.Fail("Người dùng không tồn tại.");
        }

        if (dto.PhoneNumber != null) user.PhoneNumber = dto.PhoneNumber;
        if (dto.PersonalEmail != null) user.PersonalEmail = dto.PersonalEmail;
        if (dto.Address != null) user.Address = dto.Address;
        if (dto.AvatarUrl != null) user.AvatarUrl = dto.AvatarUrl;
        user.UpdatedAt = DateTime.UtcNow;

        await _userRepository.UpdateAsync(user);
        var userDto = _userFactory.ToDto(user);

        return ApiResponse<UserDto>.Ok(userDto, "Cập nhật thông tin cá nhân thành công.");
    }
}
