using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;

namespace StudentManagement.Repositories;

public class UserRepository : Repository<User>, IUserRepository
{
    public Task<User?> GetByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return Task.FromResult<User?>(null);

        var user = _storage.Values.FirstOrDefault(u => 
            string.Equals(u.Email, email.Trim(), StringComparison.OrdinalIgnoreCase));
        
        return Task.FromResult(user);
    }

    public Task<User?> GetByStudentCodeAsync(string studentCode)
    {
        if (string.IsNullOrWhiteSpace(studentCode)) return Task.FromResult<User?>(null);

        var user = _storage.Values.OfType<StudentUser>().FirstOrDefault(s =>
            string.Equals(s.StudentCode, studentCode.Trim(), StringComparison.OrdinalIgnoreCase));

        return Task.FromResult<User?>(user);
    }

    public Task<IReadOnlyList<User>> GetByRoleAsync(UserRole role)
    {
        IReadOnlyList<User> users = _storage.Values
            .Where(u => u.Role == role)
            .OrderBy(u => u.FullName)
            .ToList();

        return Task.FromResult(users);
    }
}
