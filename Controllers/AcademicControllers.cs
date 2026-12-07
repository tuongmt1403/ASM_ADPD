using Microsoft.AspNetCore.Mvc;
using StudentManagement.Models.DTOs.Academic;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.Enums;
using StudentManagement.Security;
using StudentManagement.Services;
using System.Security.Claims;

namespace StudentManagement.Controllers;

// =========================================================================
// 1. Majors Controller
// =========================================================================
[ApiController]
[Route("api/[controller]")]
public class MajorsController : ControllerBase
{
    private readonly IMajorService _majorService;

    public MajorsController(IMajorService majorService)
    {
        _majorService = majorService;
    }

    [HttpGet]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MajorDto>>>> GetAll()
    {
        var result = await _majorService.GetAllAsync();
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<MajorDto>>> GetById(Guid id)
    {
        var result = await _majorService.GetByIdAsync(id);
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }

    [HttpPost]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<MajorDto>>> Create([FromBody] CreateMajorDto dto)
    {
        var result = await _majorService.CreateAsync(dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<MajorDto>>> Update(Guid id, [FromBody] CreateMajorDto dto)
    {
        var result = await _majorService.UpdateAsync(id, dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
    {
        var result = await _majorService.DeleteAsync(id);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
}

// =========================================================================
// 2. Class Sections Controller (Lớp học phần)
// =========================================================================
[ApiController]
[Route("api/[controller]")]
public class ClassSectionsController : ControllerBase
{
    private readonly IClassSectionService _sectionService;

    public ClassSectionsController(IClassSectionService sectionService)
    {
        _sectionService = sectionService;
    }

    [HttpGet]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ClassSectionDto>>>> GetAll()
    {
        var result = await _sectionService.GetAllAsync();
        return Ok(result);
    }

    [HttpGet("course/{courseId:guid}")]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ClassSectionDto>>>> GetByCourse(Guid courseId)
    {
        var result = await _sectionService.GetByCourseAsync(courseId);
        return Ok(result);
    }

    [HttpGet("instructor/{instructorId:guid}")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ClassSectionDto>>>> GetByInstructor(Guid instructorId)
    {
        var result = await _sectionService.GetByInstructorAsync(instructorId);
        return Ok(result);
    }

    [HttpPost]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<ClassSectionDto>>> Create([FromBody] CreateClassSectionDto dto)
    {
        var result = await _sectionService.CreateAsync(dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPut("{id:guid}/assign-instructor")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<ClassSectionDto>>> AssignInstructor(Guid id, [FromQuery] Guid instructorId)
    {
        var result = await _sectionService.AssignInstructorAsync(id, instructorId);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
    {
        var result = await _sectionService.DeleteAsync(id);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
}

// =========================================================================
// 3. Attendances Controller (Điểm danh trực tuyến)
// =========================================================================
[ApiController]
[Route("api/[controller]")]
public class AttendancesController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendancesController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [HttpPost("session")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<AttendanceSessionDto>>> CreateSession([FromBody] CreateAttendanceSessionDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Guid.TryParse(userIdClaim, out var instructorId);

        var result = await _attendanceService.CreateSessionAsync(dto, instructorId);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpGet("section/{sectionId:guid}/sessions")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AttendanceSessionDto>>>> GetSessionsBySection(Guid sectionId)
    {
        var result = await _attendanceService.GetSessionsBySectionAsync(sectionId);
        return Ok(result);
    }

    [HttpGet("session/{sessionId:guid}/records")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AttendanceRecordItemDto>>>> GetSessionRecords(Guid sessionId)
    {
        var result = await _attendanceService.GetSessionRecordsAsync(sessionId);
        return Ok(result);
    }

    [HttpPost("records")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<bool>>> SaveRecords([FromBody] SaveAttendanceRecordsDto dto)
    {
        var result = await _attendanceService.SaveRecordsAsync(dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpDelete("session/{sessionId:guid}")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteSession(Guid sessionId)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value;
        Guid.TryParse(userIdClaim, out var actorId);

        var result = await _attendanceService.DeleteSessionAsync(sessionId, actorId, role == "Admin");
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpGet("section/{sectionId:guid}/summary")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StudentAttendanceSummaryDto>>>> GetSectionSummary(Guid sectionId)
    {
        var result = await _attendanceService.GetSectionAttendanceSummaryAsync(sectionId);
        return Ok(result);
    }

    [HttpGet("my-attendance")]
    [AuthorizeRole(UserRole.Student)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StudentManagement.Models.Entities.AttendanceRecord>>>> GetMyAttendance()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var studentId))
            return Unauthorized(ApiResponse<IReadOnlyList<StudentManagement.Models.Entities.AttendanceRecord>>.Fail("Invalid claim."));

        var result = await _attendanceService.GetStudentAttendanceAsync(studentId);
        return Ok(result);
    }
}

// =========================================================================
// 4. Student Requests Controller (Dịch vụ trực tuyến & Duyệt đơn)
// =========================================================================
[ApiController]
[Route("api/[controller]")]
public class StudentRequestsController : ControllerBase
{
    private readonly IStudentRequestService _requestService;

    public StudentRequestsController(IStudentRequestService requestService)
    {
        _requestService = requestService;
    }

    [HttpPost]
    [AuthorizeRole(UserRole.Student)]
    public async Task<ActionResult<ApiResponse<StudentRequestDto>>> CreateRequest([FromBody] CreateStudentRequestDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var studentId))
            return Unauthorized(ApiResponse<StudentRequestDto>.Fail("Invalid claim."));

        var result = await _requestService.CreateRequestAsync(studentId, dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpGet("my-requests")]
    [AuthorizeRole(UserRole.Student)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StudentRequestDto>>>> GetMyRequests()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var studentId))
            return Unauthorized(ApiResponse<IReadOnlyList<StudentRequestDto>>.Fail("Invalid claim."));

        var result = await _requestService.GetMyRequestsAsync(studentId);
        return Ok(result);
    }

    [HttpGet]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StudentRequestDto>>>> GetAllRequests([FromQuery] string? status)
    {
        var result = await _requestService.GetAllRequestsAsync(status);
        return Ok(result);
    }

    [HttpPut("{id:guid}/review")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<StudentRequestDto>>> ReviewRequest(Guid id, [FromBody] ReviewStudentRequestDto dto)
    {
        var reviewerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Guid.TryParse(reviewerIdClaim, out var reviewerId);
        var reviewerName = User.FindFirst(ClaimTypes.Name)?.Value ?? "Admin";

        var result = await _requestService.ReviewRequestAsync(id, dto, reviewerId, reviewerName);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
}

// =========================================================================
// 5. Notifications & Announcements Controller
// =========================================================================
[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifService;

    public NotificationsController(INotificationService notifService)
    {
        _notifService = notifService;
    }

    [HttpGet]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<NotificationDto>>>> GetMyNotifications()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(ApiResponse<IReadOnlyList<NotificationDto>>.Fail("Invalid claim."));

        var result = await _notifService.GetMyNotificationsAsync(userId);
        return Ok(result);
    }

    [HttpPut("{id:guid}/read")]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<bool>>> MarkRead(Guid id)
    {
        var result = await _notifService.MarkAsReadAsync(id);
        return Ok(result);
    }

    [HttpGet("announcements")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AnnouncementDto>>>> GetAnnouncements()
    {
        var result = await _notifService.GetAnnouncementsAsync();
        return Ok(result);
    }

    [HttpPost("announcements")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<AnnouncementDto>>> CreateAnnouncement([FromBody] CreateAnnouncementDto dto)
    {
        var authorName = User.FindFirst(ClaimTypes.Name)?.Value ?? "Phòng Đào Tạo";
        var result = await _notifService.CreateAnnouncementAsync(dto, authorName);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
}
