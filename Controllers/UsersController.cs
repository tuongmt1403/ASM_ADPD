using Microsoft.AspNetCore.Mvc;
using StudentManagement.Models.DTOs.Auth;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.User;
using StudentManagement.Models.Enums;
using StudentManagement.Security;
using StudentManagement.Services;

namespace StudentManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>
    /// Admin/Instructor can view all users.
    /// </summary>
    [HttpGet]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserDto>>>> GetAll()
    {
        var result = await _userService.GetAllUsersAsync();
        return Ok(result);
    }

    /// <summary>
    /// View user by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<UserDto>>> GetById(Guid id)
    {
        var result = await _userService.GetUserByIdAsync(id);
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    /// <summary>
    /// Filter users by role (e.g. Student, Instructor, Admin).
    /// </summary>
    [HttpGet("role/{role}")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserDto>>>> GetByRole(UserRole role)
    {
        var result = await _userService.GetUsersByRoleAsync(role);
        return Ok(result);
    }

    /// <summary>
    /// Admin creates a new user of any role (Student, Instructor, Admin).
    /// </summary>
    [HttpPost]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<UserDto>>> CreateUser([FromBody] CreateUserDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return BadRequest(ApiResponse<UserDto>.Fail("Validation failed.", errors));
        }

        var result = await _userService.CreateUserAsync(dto);
        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result);
    }

    /// <summary>
    /// Admin updates user information.
    /// </summary>
    [HttpPut("{id:guid}")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<UserDto>>> UpdateUser(Guid id, [FromBody] UpdateUserDto dto)
    {
        var result = await _userService.UpdateUserAsync(id, dto);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Admin deletes user account.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteUser(Guid id)
    {
        var result = await _userService.DeleteUserAsync(id);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Admin views all available roles in the system.
    /// </summary>
    [HttpGet("roles")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoleDto>>>> GetAllRoles()
    {
        var result = await _userService.GetAllRolesAsync();
        return Ok(result);
    }

    /// <summary>
    /// Admin creates a new role (e.g. Student, Teacher, Course Coordinator).
    /// </summary>
    [HttpPost("roles")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> CreateRole([FromBody] CreateRoleDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return BadRequest(ApiResponse<RoleDto>.Fail("Validation failed.", errors));
        }

        var result = await _userService.CreateRoleAsync(dto);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Admin locks or unlocks a user account.
    /// </summary>
    [HttpPut("{id:guid}/active-status")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<bool>>> SetActiveStatus(Guid id, [FromQuery] bool isActive)
    {
        var result = await _userService.SetUserActiveStatusAsync(id, isActive);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    /// <summary>
    /// Admin updates student academic status (Active, Suspended, DroppedOut, Graduated).
    /// </summary>
    [HttpPut("{id:guid}/student-status")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateStudentStatus(Guid id, [FromBody] StudentManagement.Models.DTOs.Auth.UpdateStudentStatusDto dto)
    {
        var result = await _userService.UpdateStudentStatusAsync(id, dto.StudyStatus);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    /// <summary>
    /// Admin resets user password to default.
    /// </summary>
    [HttpPost("{id:guid}/reset-password")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<bool>>> ResetPassword(Guid id, [FromBody] StudentManagement.Models.DTOs.Auth.ResetPasswordDto? dto)
    {
        var pwd = dto?.NewPassword ?? "123456";
        var result = await _userService.ResetPasswordAsync(id, pwd);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    /// <summary>
    /// Advanced search and pagination for students.
    /// </summary>
    [HttpGet("students-paged")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<StudentManagement.Models.DTOs.Academic.PagedResult<UserDto>>>> GetStudentsPaged(
        [FromQuery] string? search, [FromQuery] string? major, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var result = await _userService.GetStudentsPagedAsync(search, major, status, page, pageSize);
        return Ok(result);
    }

    /// <summary>
    /// Admin batch imports students.
    /// </summary>
    [HttpPost("import-batch")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<int>>> ImportStudentsBatch([FromBody] BatchImportStudentsDto dto)
    {
        var result = await _userService.ImportStudentsBatchAsync(dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
}
