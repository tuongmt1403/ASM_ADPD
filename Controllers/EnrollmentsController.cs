using Microsoft.AspNetCore.Mvc;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.Enrollment;
using StudentManagement.Models.Enums;
using StudentManagement.Security;
using StudentManagement.Services;
using System.Security.Claims;

namespace StudentManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EnrollmentsController : ControllerBase
{
    private readonly IEnrollmentService _enrollmentService;

    public EnrollmentsController(IEnrollmentService enrollmentService)
    {
        _enrollmentService = enrollmentService;
    }

    /// <summary>
    /// Requirement 3: Admin enrolls a student into a course.
    /// Restricted to Admin role.
    /// </summary>
    [HttpPost]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<EnrollmentDto>>> EnrollStudent([FromBody] EnrollStudentDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return BadRequest(ApiResponse<EnrollmentDto>.Fail("Validation failed.", errors));
        }

        var result = await _enrollmentService.EnrollStudentAsync(dto);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Admin / Instructor views all enrollment records.
    /// </summary>
    [HttpGet]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EnrollmentDto>>>> GetAll()
    {
        var result = await _enrollmentService.GetAllEnrollmentsAsync();
        return Ok(result);
    }

    /// <summary>
    /// View all enrollments for a specific student.
    /// </summary>
    [HttpGet("student/{studentId:guid}")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EnrollmentDto>>>> GetByStudent(Guid studentId)
    {
        var result = await _enrollmentService.GetEnrollmentsByStudentAsync(studentId);
        return Ok(result);
    }

    /// <summary>
    /// Student views their own enrolled courses.
    /// </summary>
    [HttpGet("my-courses")]
    [AuthorizeRole(UserRole.Student)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EnrollmentDto>>>> GetMyCourses()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var studentId))
        {
            return Unauthorized(ApiResponse<IReadOnlyList<EnrollmentDto>>.Fail("Invalid user token claim."));
        }

        var result = await _enrollmentService.GetEnrollmentsByStudentAsync(studentId);
        return Ok(result);
    }

    /// <summary>
    /// View all students enrolled in a specific course.
    /// </summary>
    [HttpGet("course/{courseId:guid}")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EnrollmentDto>>>> GetByCourse(Guid courseId)
    {
        var result = await _enrollmentService.GetEnrollmentsByCourseAsync(courseId);
        return Ok(result);
    }

    /// <summary>
    /// Admin / Instructor updates enrollment grade and status.
    /// </summary>
    [HttpPut("{id:guid}/grade")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<EnrollmentDto>>> UpdateGrade(Guid id, [FromBody] UpdateEnrollmentGradeDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return BadRequest(ApiResponse<EnrollmentDto>.Fail("Validation failed.", errors));
        }

        var result = await _enrollmentService.UpdateGradeAsync(id, dto);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// View enrollments for a specific class section.
    /// </summary>
    [HttpGet("section/{sectionId:guid}")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EnrollmentDto>>>> GetBySection(Guid sectionId)
    {
        var result = await _enrollmentService.GetEnrollmentsBySectionAsync(sectionId);
        return Ok(result);
    }

    /// <summary>
    /// Lock or unlock grades for an enrollment.
    /// </summary>
    [HttpPut("{id:guid}/lock-grade")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<bool>>> LockGrade(Guid id, [FromQuery] bool isLocked)
    {
        var result = await _enrollmentService.LockGradesAsync(id, isLocked);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    /// <summary>
    /// Admin drops a student enrollment.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<bool>>> DropEnrollment(Guid id)
    {
        var result = await _enrollmentService.DropEnrollmentAsync(id);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }
}
