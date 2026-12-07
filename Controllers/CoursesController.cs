using Microsoft.AspNetCore.Mvc;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.Course;
using StudentManagement.Models.Enums;
using StudentManagement.Security;
using StudentManagement.Services;

namespace StudentManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courseService;

    public CoursesController(ICourseService courseService)
    {
        _courseService = courseService;
    }

    /// <summary>
    /// Authenticated users (Admin, Instructor, Student) can view all courses.
    /// </summary>
    [HttpGet]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CourseDto>>>> GetAll()
    {
        var result = await _courseService.GetAllCoursesAsync();
        return Ok(result);
    }

    /// <summary>
    /// View course details by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<CourseDto>>> GetById(Guid id)
    {
        var result = await _courseService.GetCourseByIdAsync(id);
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    /// <summary>
    /// View courses taught by a specific instructor.
    /// </summary>
    [HttpGet("instructor/{instructorId:guid}")]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CourseDto>>>> GetByInstructor(Guid instructorId)
    {
        var result = await _courseService.GetCoursesByInstructorAsync(instructorId);
        return Ok(result);
    }

    /// <summary>
    /// Admin creates a new university course.
    /// </summary>
    [HttpPost]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<CourseDto>>> CreateCourse([FromBody] CreateCourseDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return BadRequest(ApiResponse<CourseDto>.Fail("Validation failed.", errors));
        }

        var result = await _courseService.CreateCourseAsync(dto);
        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result);
    }

    /// <summary>
    /// Admin updates course information.
    /// </summary>
    [HttpPut("{id:guid}")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<CourseDto>>> UpdateCourse(Guid id, [FromBody] UpdateCourseDto dto)
    {
        var result = await _courseService.UpdateCourseAsync(id, dto);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Admin deletes a course.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteCourse(Guid id)
    {
        var result = await _courseService.DeleteCourseAsync(id);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }
}
