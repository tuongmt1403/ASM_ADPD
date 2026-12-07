using Microsoft.AspNetCore.Mvc;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Security;
using StudentManagement.Services;
using System.Security.Claims;

namespace StudentManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssistantController : ControllerBase
{
    private readonly IAssistantService _assistantService;

    public AssistantController(IAssistantService assistantService)
    {
        _assistantService = assistantService;
    }

    [HttpPost("ask")]
    [AuthorizeRole]
    public async Task<ActionResult<ApiResponse<AssistantReplyDto>>> Ask([FromBody] AssistantQueryDto dto)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value ?? "Student";
        Guid.TryParse(userIdStr, out var userId);

        var result = await _assistantService.ProcessQueryAsync(userId, role, dto?.Message ?? string.Empty);
        return Ok(result);
    }
}
