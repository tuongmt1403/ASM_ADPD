using Microsoft.AspNetCore.Mvc;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;
using StudentManagement.Security;
using System.Text;

namespace StudentManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IUserRepository _userRepo;
    private readonly ICourseRepository _courseRepo;
    private readonly IClassSectionRepository _sectionRepo;
    private readonly IEnrollmentRepository _enrollmentRepo;
    private readonly IMajorRepository _majorRepo;

    public ReportsController(
        IUserRepository userRepo,
        ICourseRepository courseRepo,
        IClassSectionRepository sectionRepo,
        IEnrollmentRepository enrollmentRepo,
        IMajorRepository majorRepo)
    {
        _userRepo = userRepo;
        _courseRepo = courseRepo;
        _sectionRepo = sectionRepo;
        _enrollmentRepo = enrollmentRepo;
        _majorRepo = majorRepo;
    }

    [HttpGet("analytics")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> GetAnalytics()
    {
        var allStudents = (await _userRepo.GetByRoleAsync(UserRole.Student)).OfType<StudentUser>().ToList();
        var allCourses = await _courseRepo.GetAllAsync();
        var allSections = await _sectionRepo.GetAllAsync();
        var allEnrollments = await _enrollmentRepo.GetAllAsync();
        var allMajors = await _majorRepo.GetAllAsync();

        // Count students by major
        var byMajor = allStudents.GroupBy(s => s.Major)
            .Select(g => new { Major = g.Key, Count = g.Count() })
            .ToList();

        // Count students by status
        var byStatus = allStudents.GroupBy(s => s.StudyStatus ?? "Active")
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToList();

        // Pass / Fail rate (Supports 10-scale: >= 4.0, and 100-scale: >= 40.0)
        int passed = allEnrollments.Count(e => e.LetterGrade != "Fail" && (
            (e.Grade.HasValue && (e.Grade >= 4.0 || (e.Grade > 10.0 && e.Grade >= 40.0))) ||
            (e.TotalScore.HasValue && (e.TotalScore >= 4.0 || (e.TotalScore > 10.0 && e.TotalScore >= 40.0)))
        ));
        int failed = allEnrollments.Count(e => e.LetterGrade == "Fail" || (
            e.Grade.HasValue && (e.Grade < 4.0 || (e.Grade > 10.0 && e.Grade < 40.0))
        ));

        var data = new
        {
            TotalStudents = allStudents.Count,
            TotalCourses = allCourses.Count,
            TotalSections = allSections.Count,
            TotalEnrollments = allEnrollments.Count,
            StudentsByMajor = byMajor,
            StudentsByStatus = byStatus,
            PassedCount = passed,
            FailedCount = failed,
            PassRate = allEnrollments.Count > 0 ? Math.Round((double)passed / allEnrollments.Count * 100, 1) : 100.0
        };

        return Ok(ApiResponse<object>.Ok(data));
    }

    [HttpGet("export-students-csv")]
    [AuthorizeRole(UserRole.Admin)]
    public async Task<IActionResult> ExportStudentsCsv()
    {
        var allStudents = (await _userRepo.GetByRoleAsync(UserRole.Student)).OfType<StudentUser>().ToList();

        var sb = new StringBuilder();
        sb.AppendLine("MSSV,HoVaTen,Email,ChuyenNganh,LopHanhChinh,TrangThai,SoDienThoai,GPA");

        foreach (var s in allStudents)
        {
            sb.AppendLine($"\"{s.StudentCode}\",\"{s.FullName}\",\"{s.Email}\",\"{s.Major}\",\"{s.AdminClass}\",\"{s.StudyStatus}\",\"{s.PhoneNumber ?? ""}\",{s.GPA ?? 0}");
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"DanhSachSinhVien_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
    }

    [HttpGet("export-section-roster-csv")]
    [AuthorizeRole(UserRole.Admin, UserRole.Instructor)]
    public async Task<IActionResult> ExportSectionRosterCsv([FromQuery] Guid sectionId)
    {
        var sec = await _sectionRepo.GetByIdAsync(sectionId);
        var enrollments = await _enrollmentRepo.GetAllAsync();
        var students = enrollments.Where(e => e.SectionId == sectionId || (sec != null && e.CourseId == sec.CourseId)).ToList();

        var sb = new StringBuilder();
        sb.AppendLine($"DANH SÁCH LỚP HỌC PHẦN: {sec?.SectionCode ?? "N/A"} - {sec?.CourseTitle ?? ""}");
        sb.AppendLine($"Giảng viên: {sec?.InstructorName ?? "N/A"} | Phòng: {sec?.Room ?? ""} | Ca: {sec?.Shift ?? ""}");
        sb.AppendLine("STT,MSSV,HoVaTen,Email,DiemChuyenCan,DiemLab,DiemThi,DiemTongKet,XepLoai");

        int index = 1;
        foreach (var s in students)
        {
            sb.AppendLine($"{index++},\"{s.StudentCode}\",\"{s.StudentName}\",\"{s.StudentEmail}\",{s.AttendanceScore ?? 0},{s.AssignmentScore ?? 0},{s.FinalExamScore ?? 0},{s.TotalScore ?? 0},\"{s.LetterGrade ?? ""}\"");
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"Lop_{sec?.SectionCode ?? "DanhSach"}_{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
