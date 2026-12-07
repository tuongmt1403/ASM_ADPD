using StudentManagement.Models.DTOs.Auth;
using StudentManagement.Models.DTOs.User;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;

namespace StudentManagement.Factories;

public interface IUserFactory
{
    User CreateUser(CreateUserDto dto, string passwordHash);
    User CreateUserFromRegister(RegisterRequestDto dto, string passwordHash);
    UserDto ToDto(User user);
}
