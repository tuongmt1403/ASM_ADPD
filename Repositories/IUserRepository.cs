using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;

namespace StudentManagement.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByStudentCodeAsync(string studentCode);
    Task<IReadOnlyList<User>> GetByRoleAsync(UserRole role);
}
