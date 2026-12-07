using StudentManagement.Models.DTOs.Auth;
using StudentManagement.Models.DTOs.User;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;

namespace StudentManagement.Factories;

/// <summary>
/// Factory Pattern: Encapsulates creation of different User subclasses based on UserRole.
/// Adheres to Single Responsibility (object creation) and Open/Closed principles.
/// </summary>
public class UserFactory : IUserFactory
{
    public User CreateUser(CreateUserDto dto, string passwordHash)
    {
        return dto.Role switch
        {
            UserRole.Admin => new AdminUser(
                email: dto.Email.Trim().ToLowerInvariant(),
                passwordHash: passwordHash,
                fullName: dto.FullName.Trim(),
                department: dto.Department ?? "Administration"
            )
            {
                PhoneNumber = dto.PhoneNumber
            },

            UserRole.Instructor => new InstructorUser(
                email: dto.Email.Trim().ToLowerInvariant(),
                passwordHash: passwordHash,
                fullName: dto.FullName.Trim(),
                faculty: dto.Faculty ?? "Information Technology",
                academicDegree: dto.AcademicDegree ?? "Master"
            )
            {
                PhoneNumber = dto.PhoneNumber
            },

            UserRole.Student => new StudentUser(
                email: dto.Email.Trim().ToLowerInvariant(),
                passwordHash: passwordHash,
                fullName: dto.FullName.Trim(),
                studentCode: string.IsNullOrWhiteSpace(dto.StudentCode) 
                    ? GenerateStudentCode(dto.Major, dto.AcademicYear) 
                    : dto.StudentCode.Trim().ToUpperInvariant(),
                major: dto.Major ?? "Software Engineering",
                academicYear: dto.AcademicYear ?? "2024-2028"
            )
            {
                PhoneNumber = dto.PhoneNumber,
                PersonalEmail = dto.PersonalEmail,
                Address = dto.Address,
                AdminClass = dto.AdminClass ?? "SE1801",
                StudyStatus = dto.StudyStatus ?? "Active",
                GPA = dto.GPA
            },

            _ => throw new ArgumentOutOfRangeException(nameof(dto.Role), $"Unsupported user role: {dto.Role}")
        };
    }

    public User CreateUserFromRegister(RegisterRequestDto dto, string passwordHash)
    {
        var createUserDto = new CreateUserDto
        {
            Email = dto.Email,
            Password = dto.Password,
            FullName = dto.FullName,
            Role = dto.Role,
            PhoneNumber = dto.PhoneNumber,
            StudentCode = dto.StudentCode,
            Major = dto.Major,
            AcademicYear = dto.AcademicYear,
            Faculty = dto.Faculty,
            AcademicDegree = dto.AcademicDegree,
            Department = dto.Department
        };

        return CreateUser(createUserDto, passwordHash);
    }

    public UserDto ToDto(User user)
    {
        var dto = new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role.ToString(),
            PhoneNumber = user.PhoneNumber,
            PersonalEmail = user.PersonalEmail,
            Address = user.Address,
            AvatarUrl = user.AvatarUrl,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };

        switch (user)
        {
            case StudentUser student:
                dto.StudentCode = student.StudentCode;
                dto.Major = student.Major;
                dto.AcademicYear = student.AcademicYear;
                dto.StudyStatus = student.StudyStatus;
                dto.AdminClass = student.AdminClass;
                dto.TotalCompletedCredits = student.TotalCompletedCredits;
                dto.GPA = student.GPA;
                break;

            case InstructorUser instructor:
                dto.Faculty = instructor.Faculty;
                dto.AcademicDegree = instructor.AcademicDegree;
                break;

            case AdminUser admin:
                dto.Department = admin.Department;
                break;
        }

        return dto;
    }

    private static int _studentSequence = 100;
    private static readonly object _seqLock = new();

    public static string GenerateStudentCode(string? major, string? academicYear)
    {
        string yearPrefix = "26";
        if (!string.IsNullOrWhiteSpace(academicYear) && academicYear.Length >= 4 && int.TryParse(academicYear[..4], out var y))
        {
            yearPrefix = (y % 100).ToString("D2");
        }

        string majorCode = "SE";
        if (!string.IsNullOrWhiteSpace(major))
        {
            var m = major.ToUpperInvariant();
            if (m.Contains("GRAPHIC") || m.Contains("DESIGN")) majorCode = "GD";
            else if (m.Contains("BUSINESS")) majorCode = "BM";
            else if (m.Contains("IT") || m.Contains("INFORMATION")) majorCode = "IT";
        }

        int seq;
        lock (_seqLock)
        {
            _studentSequence++;
            seq = _studentSequence;
        }

        return $"STU{yearPrefix}{majorCode}{seq:D3}";
    }
}
