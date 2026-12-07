using System.Text;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;

namespace StudentManagement.Services;

public class AssistantQueryDto
{
    public string Message { get; set; } = string.Empty;
}

public class AssistantReplyDto
{
    public string Reply { get; set; } = string.Empty;
    public string? SuggestedRoute { get; set; }
    public string? SuggestedActionLabel { get; set; }
    public List<string> QuickSuggestions { get; set; } = new();
}

public interface IAssistantService
{
    Task<ApiResponse<AssistantReplyDto>> ProcessQueryAsync(Guid userId, string role, string message);
}

/// <summary>
/// Single Responsibility: Context-aware Smart University Assistant.
/// Queries live repositories to answer personalized academic, schedule, exam, tuition, and analytics questions.
/// </summary>
public class AssistantService : IAssistantService
{
    private readonly IUserRepository _userRepo;
    private readonly ICourseRepository _courseRepo;
    private readonly IClassSectionRepository _sectionRepo;
    private readonly IEnrollmentRepository _enrollmentRepo;
    private readonly IExamScheduleRepository _examRepo;
    private readonly ITuitionFeeRepository _tuitionRepo;
    private readonly IConductScoreRepository _conductRepo;
    private readonly IStudentRequestRepository _requestRepo;

    public AssistantService(
        IUserRepository userRepo,
        ICourseRepository courseRepo,
        IClassSectionRepository sectionRepo,
        IEnrollmentRepository enrollmentRepo,
        IExamScheduleRepository examRepo,
        ITuitionFeeRepository tuitionRepo,
        IConductScoreRepository conductRepo,
        IStudentRequestRepository requestRepo)
    {
        _userRepo = userRepo;
        _courseRepo = courseRepo;
        _sectionRepo = sectionRepo;
        _enrollmentRepo = enrollmentRepo;
        _examRepo = examRepo;
        _tuitionRepo = tuitionRepo;
        _conductRepo = conductRepo;
        _requestRepo = requestRepo;
    }

    public async Task<ApiResponse<AssistantReplyDto>> ProcessQueryAsync(Guid userId, string role, string message)
    {
        var q = (message ?? string.Empty).Trim().ToLowerInvariant();
        var user = await _userRepo.GetByIdAsync(userId);
        var userName = user?.FullName ?? "bạn";

        if (role == "Student")
            return ApiResponse<AssistantReplyDto>.Ok(await HandleStudentQueryAsync(userId, userName, q));

        if (role == "Instructor")
            return ApiResponse<AssistantReplyDto>.Ok(await HandleInstructorQueryAsync(userId, userName, q));

        return ApiResponse<AssistantReplyDto>.Ok(await HandleAdminQueryAsync(userName, q));
    }

    private async Task<AssistantReplyDto> HandleStudentQueryAsync(Guid studentId, string name, string q)
    {
        var defaultChips = new List<string>
        {
            "Lịch học tuần này của tôi?",
            "Điểm GPA & kết quả học tập?",
            "Lịch thi sắp tới & điều kiện thi?",
            "Tôi còn nợ bao nhiêu học phí?",
            "Điểm rèn luyện của tôi?",
            "Gợi ý môn nên đăng ký kỳ tới?"
        };

        // 1. Học phí / Công nợ
        if (q.Contains("học phí") || q.Contains("nợ") || q.Contains("tiền") || q.Contains("thanh toán") || q.Contains("tuition"))
        {
            var fees = await _tuitionRepo.GetByStudentIdAsync(studentId);
            var unpaid = fees.Where(f => f.Status != "Paid").ToList();
            var totalDebt = unpaid.Sum(f => f.Amount - f.PaidAmount);

            if (unpaid.Count == 0)
            {
                return new AssistantReplyDto
                {
                    Reply = $"🎉 Tuyệt vời **{name}**! Bạn đã hoàn thành toàn bộ học phí và hiện **không còn khoản công nợ nào**.",
                    SuggestedRoute = "/tuition",
                    SuggestedActionLabel = "Xem biên lai học phí",
                    QuickSuggestions = defaultChips
                };
            }

            var sb = new StringBuilder();
            sb.AppendLine($"💳 **{name}** hiện có **{unpaid.Count} khoản chưa thanh toán** với tổng công nợ **{totalDebt:N0} ₫**:");
            foreach (var f in unpaid)
            {
                sb.AppendLine($"• **{f.Title}**: {f.Amount:N0} ₫ (Hạn nộp: {f.DueDate:dd/MM/yyyy})");
            }
            sb.Append("Bạn có thể thanh toán nhanh qua mã **VietQR** ngay tại mục Học phí.");

            return new AssistantReplyDto
            {
                Reply = sb.ToString(),
                SuggestedRoute = "/tuition",
                SuggestedActionLabel = "Thanh toán VietQR ngay",
                QuickSuggestions = defaultChips
            };
        }

        // 2. Lịch thi / Cấm thi
        if (q.Contains("thi") || q.Contains("exam") || q.Contains("cấm thi"))
        {
            var enrollments = await _enrollmentRepo.GetByStudentIdAsync(studentId);
            var courseIds = enrollments.Select(e => e.CourseId).ToHashSet();
            var exams = (await _examRepo.GetAllAsync()).Where(e => courseIds.Contains(e.CourseId)).OrderBy(e => e.ExamDate).ToList();

            if (exams.Count == 0)
            {
                return new AssistantReplyDto
                {
                    Reply = $"📅 Hiện tại chưa có lịch thi nào được công bố cho các học phần của **{name}**.",
                    SuggestedRoute = "/exams",
                    SuggestedActionLabel = "Mở trang Lịch thi",
                    QuickSuggestions = defaultChips
                };
            }

            var sb = new StringBuilder();
            sb.AppendLine($"📝 Lịch thi sắp tới của **{name}** ({exams.Count} môn):");
            foreach (var ex in exams)
            {
                var enr = enrollments.FirstOrDefault(e => e.CourseId == ex.CourseId);
                bool barred = enr != null && enr.TotalSessions > 0 && ((double)enr.AbsencesCount / enr.TotalSessions) > 0.2;
                var statusIcon = barred ? "⚠️ Cấm thi" : "✅ Đủ ĐK";
                sb.AppendLine($"• **{ex.CourseCode}** – {ex.ExamDate:dd/MM/yyyy} ({ex.ExamTime}) | Phòng **{ex.Room}** | {statusIcon}");
            }

            return new AssistantReplyDto
            {
                Reply = sb.ToString(),
                SuggestedRoute = "/exams",
                SuggestedActionLabel = "Xem chi tiết Lịch thi",
                QuickSuggestions = defaultChips
            };
        }

        // 3. Điểm số / GPA
        if (q.Contains("điểm") && !q.Contains("rèn luyện") || q.Contains("gpa") || q.Contains("trượt") || q.Contains("kết quả"))
        {
            var enrollments = await _enrollmentRepo.GetByStudentIdAsync(studentId);
            var graded = enrollments.Where(e => (e.TotalScore ?? e.Grade).HasValue).ToList();
            if (graded.Count == 0)
            {
                return new AssistantReplyDto
                {
                    Reply = $"📊 Hiện chưa có môn học nào được công bố điểm cho **{name}**.",
                    SuggestedRoute = "/my-grades",
                    SuggestedActionLabel = "Xem bảng điểm",
                    QuickSuggestions = defaultChips
                };
            }

            double avg10 = graded.Average(e =>
            {
                var s = (e.TotalScore ?? e.Grade)!.Value;
                return s > 10.0 ? s / 10.0 : s;
            });
            double gpa4 = Math.Round((avg10 / 10.0) * 4.0, 2);
            string rank = gpa4 >= 3.6 ? "Xuất sắc 🏆" : gpa4 >= 3.2 ? "Giỏi 🌟" : gpa4 >= 2.5 ? "Khá 👍" : "Trung bình";

            var sb = new StringBuilder();
            sb.AppendLine($"🏆 Kết quả học tập hiện tại của **{name}**:");
            sb.AppendLine($"• **GPA tích lũy:** **{gpa4:F2} / 4.00** (Xếp loại dự kiến: **{rank}**)");
            foreach (var e in graded)
            {
                sb.AppendLine($"• **{e.CourseCode}**: {e.TotalScore ?? e.Grade} ({e.LetterGrade ?? "Đạt"})");
            }
            sb.Append("💡 Mẹo: Bạn có thể dùng **Phòng Mô phỏng GPA** để thử kéo điểm các môn kỳ tới!");

            return new AssistantReplyDto
            {
                Reply = sb.ToString(),
                SuggestedRoute = "/gpa-simulator",
                SuggestedActionLabel = "Mở Mô phỏng GPA 🎯",
                QuickSuggestions = defaultChips
            };
        }

        // 4. Điểm rèn luyện
        if (q.Contains("rèn luyện") || q.Contains("ngoại khóa") || q.Contains("conduct"))
        {
            var conducts = await _conductRepo.GetByStudentIdAsync(studentId);
            if (conducts.Count == 0)
            {
                return new AssistantReplyDto
                {
                    Reply = "⭐ Chưa có dữ liệu điểm rèn luyện nào được ghi nhận.",
                    SuggestedRoute = "/conduct",
                    SuggestedActionLabel = "Xem Điểm rèn luyện",
                    QuickSuggestions = defaultChips
                };
            }
            var avg = Math.Round(conducts.Average(c => c.Score));
            var latest = conducts.First();
            return new AssistantReplyDto
            {
                Reply = $"⭐ Điểm rèn luyện trung bình của **{name}** là **{avg}/100**.\n• Kỳ gần nhất (**{latest.Semester}**): **{latest.Score}/100** – Xếp loại **{latest.Rank}**.",
                SuggestedRoute = "/conduct",
                SuggestedActionLabel = "Xem chi tiết Điểm rèn luyện",
                QuickSuggestions = defaultChips
            };
        }

        // 5. Lịch học / Thời khóa biểu
        if (q.Contains("lịch học") || q.Contains("học gì") || q.Contains("thời khóa biểu") || q.Contains("tkb") || q.Contains("phòng"))
        {
            var enrollments = (await _enrollmentRepo.GetByStudentIdAsync(studentId)).Where(e => e.Status != EnrollmentStatus.Dropped).ToList();
            var sb = new StringBuilder();
            sb.AppendLine($"📅 Thời khóa biểu tuần này của **{name}** ({enrollments.Count} môn):");
            foreach (var e in enrollments)
            {
                sb.AppendLine($"• **{e.CourseCode} – {e.CourseTitle}** | {e.DaysOfWeek ?? "Thứ 2, Thứ 5"} • **{e.Shift ?? "Ca 1"}** | Phòng **{e.Room ?? "P.302"}**");
            }
            return new AssistantReplyDto
            {
                Reply = sb.ToString(),
                SuggestedRoute = "/timetable",
                SuggestedActionLabel = "Mở Thời khóa biểu tuần",
                QuickSuggestions = defaultChips
            };
        }

        // 6. Gợi ý môn đăng ký kỳ tới
        if (q.Contains("gợi ý") || q.Contains("đăng ký") || q.Contains("lộ trình") || q.Contains("tiên quyết"))
        {
            var enrollments = await _enrollmentRepo.GetByStudentIdAsync(studentId);
            var passedCodes = enrollments.Where(e => e.Status == EnrollmentStatus.Completed || e.LetterGrade != "Fail").Select(e => e.CourseCode).ToHashSet();
            var allCourses = await _courseRepo.GetAllAsync();
            var eligibleNext = allCourses.Where(c => !passedCodes.Contains(c.CourseCode) &&
                (c.PrerequisiteCodes == null || c.PrerequisiteCodes.All(p => passedCodes.Contains(p)))).ToList();

            if (eligibleNext.Count == 0)
            {
                return new AssistantReplyDto
                {
                    Reply = $"🎓 Bạn đã đăng ký hoặc hoàn thành tất cả các học phần hiện có trong chương trình khung!",
                    SuggestedRoute = "/progress",
                    SuggestedActionLabel = "Xem Khung đào tạo",
                    QuickSuggestions = defaultChips
                };
            }

            var sb = new StringBuilder();
            sb.AppendLine($"🧭 Dựa trên các môn tiên quyết bạn đã vượt qua, **Trợ lý AI gợi ý {eligibleNext.Count} môn** bạn đủ điều kiện đăng ký ngay:");
            foreach (var c in eligibleNext)
            {
                sb.AppendLine($"• **{c.CourseCode} – {c.Title}** ({c.Credits} tín chỉ • HK khuyến nghị: {c.RecommendedSemester})");
            }

            return new AssistantReplyDto
            {
                Reply = sb.ToString(),
                SuggestedRoute = "/registration",
                SuggestedActionLabel = "Đi tới Đăng ký tín chỉ",
                QuickSuggestions = defaultChips
            };
        }

        return new AssistantReplyDto
        {
            Reply = $"Xin chào **{name}** 👋! Tôi là **SIMS AI Campus Assistant**.\nTôi có thể tra cứu trực tiếp dữ liệu thật của bạn về: **Thời khóa biểu**, **Lịch thi & cấm thi**, **Điểm GPA**, **Học phí & công nợ**, **Điểm rèn luyện** và **Tư vấn đăng ký môn học**.\nHãy chọn một câu hỏi gợi ý bên dưới hoặc gõ điều bạn muốn hỏi nhé!",
            QuickSuggestions = defaultChips
        };
    }

    private async Task<AssistantReplyDto> HandleInstructorQueryAsync(Guid instructorId, string name, string q)
    {
        var chips = new List<string>
        {
            "Lịch giảng dạy tuần này của tôi?",
            "Lịch coi thi được phân công?",
            "Tổng số sinh viên tôi đang dạy?"
        };

        var sections = (await _sectionRepo.GetAllAsync()).Where(s => s.InstructorId == instructorId).ToList();

        if (q.Contains("thi") || q.Contains("coi thi"))
        {
            var exams = await _examRepo.GetByProctorIdAsync(instructorId);
            var sb = new StringBuilder();
            sb.AppendLine($"📝 Lịch coi thi của giảng viên **{name}** ({exams.Count} ca):");
            foreach (var ex in exams)
                sb.AppendLine($"• **{ex.CourseCode}** ({ex.SectionCode}) | {ex.ExamDate:dd/MM/yyyy} • {ex.ExamTime} | Phòng **{ex.Room}**");

            return new AssistantReplyDto
            {
                Reply = sb.ToString(),
                SuggestedRoute = "/exams",
                SuggestedActionLabel = "Mở Lịch coi thi",
                QuickSuggestions = chips
            };
        }

        if (q.Contains("dạy") || q.Contains("lịch") || q.Contains("lớp") || q.Contains("sinh viên"))
        {
            var totalSv = sections.Sum(s => s.EnrolledCount);
            var sb = new StringBuilder();
            sb.AppendLine($"👨‍🏫 Giảng viên **{name}** đang phụ trách **{sections.Count} lớp học phần** (Tổng **{totalSv} sinh viên**):");
            foreach (var s in sections)
                sb.AppendLine($"• **{s.SectionCode} ({s.CourseCode})** | {s.DaysOfWeek} • {s.Shift} | Phòng **{s.Room}** ({s.EnrolledCount}/{s.maxCapacityText()})");

            return new AssistantReplyDto
            {
                Reply = sb.ToString(),
                SuggestedRoute = "/teaching",
                SuggestedActionLabel = "Mở Thời khóa biểu giảng dạy",
                QuickSuggestions = chips
            };
        }

        return new AssistantReplyDto
        {
            Reply = $"Xin chào thầy/cô **{name}** 👋! Tôi có thể tra cứu nhanh **Lịch giảng dạy theo tuần**, **Lịch coi thi**, hoặc giúp thầy/cô mở nhanh **Điểm danh** & **Sổ điểm**.",
            QuickSuggestions = chips
        };
    }

    private async Task<AssistantReplyDto> HandleAdminQueryAsync(string name, string q)
    {
        var chips = new List<string>
        {
            "Báo cáo tổng quan toàn trường?",
            "Tình hình thu học phí & công nợ?",
            "Có bao nhiêu đơn sinh viên chờ duyệt?"
        };

        if (q.Contains("học phí") || q.Contains("công nợ") || q.Contains("doanh thu"))
        {
            var fees = await _tuitionRepo.GetAllAsync();
            var collected = fees.Sum(f => f.PaidAmount);
            var debt = fees.Sum(f => Math.Max(0, f.Amount - f.PaidAmount));
            return new AssistantReplyDto
            {
                Reply = $"💰 **Báo cáo Tài chính Học phí toàn trường:**\n• Đã thu: **{collected:N0} ₫**\n• Công nợ chưa thu: **{debt:N0} ₫**\n• Tổng số hóa đơn phát hành: **{fees.Count}**.",
                SuggestedRoute = "/tuition",
                SuggestedActionLabel = "Mở Quản lý Học phí",
                QuickSuggestions = chips
            };
        }

        if (q.Contains("đơn") || q.Contains("duyệt"))
        {
            var reqs = await _requestRepo.GetAllAsync();
            var pending = reqs.Count(r => r.Status == "Pending");
            return new AssistantReplyDto
            {
                Reply = $"📋 Hiện có **{pending} đơn từ sinh viên đang chờ duyệt** (trên tổng số {reqs.Count} đơn trong hệ thống).",
                SuggestedRoute = "/requests",
                SuggestedActionLabel = "Duyệt đơn ngay",
                QuickSuggestions = chips
            };
        }

        var students = await _userRepo.GetByRoleAsync(UserRole.Student);
        var courses = await _courseRepo.GetAllAsync();
        var sections = await _sectionRepo.GetAllAsync();
        var exams = await _examRepo.GetAllAsync();

        return new AssistantReplyDto
        {
            Reply = $"📊 **Tổng quan Hệ thống SIMS ({name}):**\n• Sinh viên: **{students.Count}**\n• Môn học đào tạo: **{courses.Count}**\n• Lớp học phần đang mở: **{sections.Count}**\n• Lịch thi đã công bố: **{exams.Count}**.",
            SuggestedRoute = "/reports",
            SuggestedActionLabel = "Xem Báo cáo Chi tiết",
            QuickSuggestions = chips
        };
    }
}

internal static class SectionHelperExt
{
    public static string maxCapacityText(this ClassSection s) => $"{s.MaxCapacity} SV";
}
