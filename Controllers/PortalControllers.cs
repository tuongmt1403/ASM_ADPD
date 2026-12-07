using Microsoft.AspNetCore.Mvc;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.Portal;
using StudentManagement.Models.Enums;
using StudentManagement.Security;
using StudentManagement.Services;
using System.Security.Claims;

namespace StudentManagement.Controllers;

// =========================================================================
// 1. Exams Controller (Lịch thi kết thúc học phần)
// =========================================================================
[ApiController]
[Route("api/[controller]")]
public class ExamsController : ControllerBase
{
    private readonly IExamScheduleService _examService;

    public ExamsController(IExamScheduleService examService)
    {
        _examService = examService;
    }

    [HttpGet]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ExamScheduleDto>>>> GetExams()
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value;
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (role == "Student" && Guid.TryParse(userIdStr, out var studentId))
            return Ok(await _examService.GetForStudentAsync(studentId));

        if (role == "Instructor" && Guid.TryParse(userIdStr, out var instructorId))
            return Ok(await _examService.GetForInstructorAsync(instructorId));

        return Ok(await _examService.GetAllAsync());
    }

    [HttpPost]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<ExamScheduleDto>>> Create([FromBody] CreateExamScheduleDto dto)
    {
        var result = await _examService.CreateAsync(dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
    {
        var result = await _examService.DeleteAsync(id);
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }
}

// =========================================================================
// 2. Tuitions Controller (Học phí & Công nợ sinh viên)
// =========================================================================
[ApiController]
[Route("api/[controller]")]
public class TuitionsController : ControllerBase
{
    private readonly ITuitionFeeService _tuitionService;

    public TuitionsController(ITuitionFeeService tuitionService)
    {
        _tuitionService = tuitionService;
    }

    [HttpGet]
    [AuthorizeRole(UserRole.Admin, UserRole.Student)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionFeeDto>>>> GetTuitions()
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value;
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (role == "Student" && Guid.TryParse(userIdStr, out var studentId))
            return Ok(await _tuitionService.GetByStudentAsync(studentId));

        return Ok(await _tuitionService.GetAllAsync());
    }

    [HttpPost]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<int>>> Create([FromBody] CreateTuitionFeeDto dto)
    {
        var result = await _tuitionService.CreateTuitionAsync(dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPost("{id:guid}/pay")]
    [AuthorizeRole(UserRole.Admin, UserRole.Student)]
    public async Task<ActionResult<ApiResponse<TuitionFeeDto>>> Pay(Guid id, [FromBody] PayTuitionDto? dto)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value;
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Guid.TryParse(userIdStr, out var actorId);

        var result = await _tuitionService.PayTuitionAsync(id, actorId, role == "Admin", dto ?? new PayTuitionDto());
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
}

// =========================================================================
// 3. Materials Controller (Thư viện Tài liệu thật - Upload / View / Download)
// =========================================================================
[ApiController]
[Route("api/[controller]")]
public class MaterialsController : ControllerBase
{
    private readonly ICourseMaterialService _materialService;
    private readonly IWebHostEnvironment _env;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx",
        ".txt", ".md", ".html", ".htm", ".cs", ".sql", ".json", ".zip", ".rar", ".png", ".jpg", ".jpeg"
    };

    public MaterialsController(ICourseMaterialService materialService, IWebHostEnvironment env)
    {
        _materialService = materialService;
        _env = env;
    }

    private string GetUploadRoot()
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var dir = Path.Combine(webRoot, "uploads", "materials");
        Directory.CreateDirectory(dir);
        return dir;
    }

    [HttpGet]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CourseMaterialDto>>>> GetAll([FromQuery] Guid? courseId)
    {
        return Ok(await _materialService.GetAllAsync(courseId));
    }

    [HttpPost]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<CourseMaterialDto>>> Create([FromBody] CreateCourseMaterialDto dto)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = User.FindFirst(ClaimTypes.Name)?.Value ?? "Giảng viên";
        Guid.TryParse(userIdStr, out var uploaderId);

        var result = await _materialService.CreateAsync(uploaderId, userName, dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPost("upload")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    [RequestSizeLimit(26_214_400)] // 25 MB
    public async Task<ActionResult<ApiResponse<CourseMaterialDto>>> UploadFile(
        [FromForm] Guid courseId,
        [FromForm] string title,
        [FromForm] string category,
        [FromForm] string? description,
        IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse<CourseMaterialDto>.Fail("Vui lòng chọn tệp tài liệu để tải lên."));

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            return BadRequest(ApiResponse<CourseMaterialDto>.Fail($"Định dạng tệp '{ext}' không được hỗ trợ. Cho phép: PDF, DOCX, PPTX, XLSX, TXT, HTML, CS, SQL, ZIP, PNG, JPG."));

        var safeOriginalName = Path.GetFileName(file.FileName);
        var storedName = $"{Guid.NewGuid():N}_{safeOriginalName}";
        var uploadRoot = GetUploadRoot();
        var fullPath = Path.Combine(uploadRoot, storedName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = User.FindFirst(ClaimTypes.Name)?.Value ?? "Giảng viên";
        Guid.TryParse(userIdStr, out var uploaderId);

        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        var result = await _materialService.CreateWithFileAsync(
            uploaderId, userName, courseId, title, string.IsNullOrWhiteSpace(category) ? "Slide" : category,
            description ?? string.Empty, safeOriginalName, storedName, contentType, file.Length);

        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var item = await _materialService.GetEntityByIdAsync(id);
        if (item == null || string.IsNullOrEmpty(item.StoredFileName))
            return NotFound(ApiResponse<object>.Fail("Không tìm thấy tệp tài liệu."));

        var fullPath = Path.Combine(GetUploadRoot(), item.StoredFileName);
        if (!System.IO.File.Exists(fullPath))
            return NotFound(ApiResponse<object>.Fail("Tệp vật lý không tồn tại trên máy chủ."));

        var bytes = await System.IO.File.ReadAllBytesAsync(fullPath);
        return File(bytes, item.ContentType, item.FileName);
    }

    [HttpGet("{id:guid}/view")]
    public async Task<IActionResult> ViewInline(Guid id)
    {
        var item = await _materialService.GetEntityByIdAsync(id);
        if (item == null || string.IsNullOrEmpty(item.StoredFileName))
            return NotFound(ApiResponse<object>.Fail("Không tìm thấy tệp tài liệu."));

        var fullPath = Path.Combine(GetUploadRoot(), item.StoredFileName);
        if (!System.IO.File.Exists(fullPath))
            return NotFound(ApiResponse<object>.Fail("Tệp vật lý không tồn tại trên máy chủ."));

        var bytes = await System.IO.File.ReadAllBytesAsync(fullPath);
        Response.Headers["Content-Disposition"] = $"inline; filename=\"{Uri.EscapeDataString(item.FileName)}\"";
        return File(bytes, item.ContentType);
    }

    [HttpDelete("{id:guid}")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
    {
        var result = await _materialService.DeleteAsync(id, GetUploadRoot());
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }
}

// =========================================================================
// 4. Conduct Controller (Điểm rèn luyện sinh viên)
// =========================================================================
[ApiController]
[Route("api/[controller]")]
public class ConductController : ControllerBase
{
    private readonly IConductScoreService _conductService;

    public ConductController(IConductScoreService conductService)
    {
        _conductService = conductService;
    }

    [HttpGet]
    [AuthorizeRole(UserRole.Admin, UserRole.Student)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ConductScoreDto>>>> GetAll()
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value;
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (role == "Student" && Guid.TryParse(userIdStr, out var studentId))
            return Ok(await _conductService.GetByStudentAsync(studentId));

        return Ok(await _conductService.GetAllAsync());
    }

    [HttpPost]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<ConductScoreDto>>> Upsert([FromBody] UpsertConductScoreDto dto)
    {
        var userName = User.FindFirst(ClaimTypes.Name)?.Value ?? "Phòng Công tác Sinh viên";
        var result = await _conductService.UpsertAsync(dto, userName);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
}
