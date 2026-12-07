using System.Security.Claims;
using StudentManagement.Models.Entities;

namespace StudentManagement.Security;

public interface ITokenService
{
    string GenerateToken(User user);
    ClaimsPrincipal? ValidateToken(string token);
}
