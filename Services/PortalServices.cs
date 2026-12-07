using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.Portal;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;

namespace StudentManagement.Services;

// =========================================================================
// 1. Exam Schedule Service (Lịch thi kết thúc học phần)
// =========================================================================
public interface IExamScheduleService
{
    Task<ApiResponse<IReadOnlyList<ExamScheduleDto>>> GetAllAsync();
    Task<ApiResponse<IReadOnlyList<ExamScheduleDto>>> GetForStudentAsync(Guid studentId);
    Task<ApiResponse<IReadOnlyList<ExamScheduleDto>>> GetForInstructorAsync(Guid instructorId);
    Task<ApiResponse<ExamScheduleDto>> CreateAsync(CreateExamScheduleDto dto);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}

public class ExamScheduleService : IExamScheduleService
{
    private readonly IExamScheduleRepository _examRepo;
    private readonly ICourseRepository _courseRepo;
    private readonly IClassSectionRepository _sectionRepo;
    private readonly IUserRepository _userRepo;
    private readonly IEnrollmentRepository _enrollmentRepo;

    public ExamScheduleService(
        IExamScheduleRepository examRepo,
        ICourseRepository courseRepo,
        IClassSectionRepository sectionRepo,
        IUserRepository userRepo,
        IEnrollmentRepository enrollmentRepo)
    {
        _examRepo = examRepo;
        _courseRepo = courseRepo;
        _sectionRepo = sectionRepo;
        _userRepo = userRepo;
        _enrollmentRepo = enrollmentRepo;
    }

    public async Task<ApiResponse<IReadOnlyList<ExamScheduleDto>>> GetAllAsync()
    {
        var exams = await _examRepo.GetAllAsync();
        var list = exams.OrderBy(e => e.ExamDate).Select(e => MapToDto(e, true, "Đủ điều kiện dự thi")).ToList();
        return ApiResponse<IReadOnlyList<ExamScheduleDto>>.Ok(list);
    }

    public async Task<ApiResponse<IReadOnlyList<ExamScheduleDto>>> GetForStudentAsync(Guid studentId)
    {
        var enrollments = await _enrollmentRepo.GetByStudentIdAsync(studentId);
        var enrolledCourseIds = enrollments.Select(e => e.CourseId).ToHashSet();
        var allExams = await _examRepo.GetAllAsync();

        var studentExams = new List<ExamScheduleDto>();
        foreach (var exam in allExams.Where(x => enrolledCourseIds.Contains(x.CourseId)).OrderBy(x => x.ExamDate))
        {
            var enrollment = enrollments.FirstOrDefault(e => e.CourseId == exam.CourseId);
            bool eligible = true;
            string note = "Đủ điều kiện dự thi";

            if (enrollment != null && enrollment.TotalSessions > 0)
            {
                double absenceRate = (double)enrollment.AbsencesCount / enrollment.TotalSessions;
                if (absenceRate > 0.2)
                {
                    eligible = false;
                    note = $"Cấm thi (Vắng {enrollment.AbsencesCount}/{enrollment.TotalSessions} buổi > 20%)";
                }
            }

            studentExams.Add(MapToDto(exam, eligible, note));
        }

        return ApiResponse<IReadOnlyList<ExamScheduleDto>>.Ok(studentExams);
    }

    public async Task<ApiResponse<IReadOnlyList<ExamScheduleDto>>> GetForInstructorAsync(Guid instructorId)
    {
        var exams = await _examRepo.GetByProctorIdAsync(instructorId);
        if (exams.Count == 0)
        {
            // Fallback to all exams if instructor has none explicitly assigned
            exams = await _examRepo.GetAllAsync();
        }
        var list = exams.OrderBy(e => e.ExamDate).Select(e => MapToDto(e, true, "Phân công coi thi")).ToList();
        return ApiResponse<IReadOnlyList<ExamScheduleDto>>.Ok(list);
    }

    public async Task<ApiResponse<ExamScheduleDto>> CreateAsync(CreateExamScheduleDto dto)
    {
        var course = await _courseRepo.GetByIdAsync(dto.CourseId);
        if (course == null)
            return ApiResponse<ExamScheduleDto>.Fail("Không tìm thấy môn học.");

        string sectionCode = course.CourseCode + "_ALL";
        if (dto.SectionId.HasValue)
        {
            var sec = await _sectionRepo.GetByIdAsync(dto.SectionId.Value);
            if (sec != null) sectionCode = sec.SectionCode;
        }

        string proctorName = "Ban Khảo Thí";
        if (dto.ProctorId.HasValue)
        {
            var proctor = await _userRepo.GetByIdAsync(dto.ProctorId.Value);
            if (proctor != null) proctorName = proctor.FullName;
        }

        var exam = new ExamSchedule(
            course.Id, course.CourseCode, course.Title, dto.SectionId, sectionCode,
            dto.Semester, dto.ExamDate, dto.ExamTime, dto.Room, dto.ExamFormat,
            dto.ProctorId, proctorName, dto.Note);

        await _examRepo.AddAsync(exam);
        return ApiResponse<ExamScheduleDto>.Ok(MapToDto(exam, true, "Đủ điều kiện dự thi"), "Tạo lịch thi thành công.");
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id)
    {
        var deleted = await _examRepo.DeleteAsync(id);
        return deleted
            ? ApiResponse<bool>.Ok(true, "Đã xóa lịch thi.")
            : ApiResponse<bool>.Fail("Không tìm thấy lịch thi.");
    }

    private static ExamScheduleDto MapToDto(ExamSchedule e, bool eligible, string eligibilityNote) => new()
    {
        Id = e.Id,
        CourseId = e.CourseId,
        CourseCode = e.CourseCode,
        CourseTitle = e.CourseTitle,
        SectionId = e.SectionId,
        SectionCode = e.SectionCode,
        Semester = e.Semester,
        ExamDate = e.ExamDate,
        ExamTime = e.ExamTime,
        Room = e.Room,
        ExamFormat = e.ExamFormat,
        ProctorId = e.ProctorId,
        ProctorName = e.ProctorName,
        Note = e.Note,
        IsEligible = eligible,
        EligibilityNote = eligibilityNote
    };
}

// =========================================================================
// 2. Tuition Fee Service (Học phí & Thanh toán công nợ)
// =========================================================================
public interface ITuitionFeeService
{
    Task<ApiResponse<IReadOnlyList<TuitionFeeDto>>> GetAllAsync();
    Task<ApiResponse<IReadOnlyList<TuitionFeeDto>>> GetByStudentAsync(Guid studentId);
    Task<ApiResponse<int>> CreateTuitionAsync(CreateTuitionFeeDto dto);
    Task<ApiResponse<TuitionFeeDto>> PayTuitionAsync(Guid tuitionId, Guid actorId, bool isAdmin, PayTuitionDto dto);
}

public class TuitionFeeService : ITuitionFeeService
{
    private readonly ITuitionFeeRepository _tuitionRepo;
    private readonly IUserRepository _userRepo;
    private readonly INotificationRepository _notifRepo;

    public TuitionFeeService(
        ITuitionFeeRepository tuitionRepo,
        IUserRepository userRepo,
        INotificationRepository notifRepo)
    {
        _tuitionRepo = tuitionRepo;
        _userRepo = userRepo;
        _notifRepo = notifRepo;
    }

    public async Task<ApiResponse<IReadOnlyList<TuitionFeeDto>>> GetAllAsync()
    {
        var list = await _tuitionRepo.GetAllAsync();
        return ApiResponse<IReadOnlyList<TuitionFeeDto>>.Ok(list.Select(MapToDto).ToList());
    }

    public async Task<ApiResponse<IReadOnlyList<TuitionFeeDto>>> GetByStudentAsync(Guid studentId)
    {
        var list = await _tuitionRepo.GetByStudentIdAsync(studentId);
        return ApiResponse<IReadOnlyList<TuitionFeeDto>>.Ok(list.Select(MapToDto).ToList());
    }

    public async Task<ApiResponse<int>> CreateTuitionAsync(CreateTuitionFeeDto dto)
    {
        var targets = new List<StudentUser>();
        if (dto.StudentId.HasValue)
        {
            var user = await _userRepo.GetByIdAsync(dto.StudentId.Value);
            if (user is StudentUser stu) targets.Add(stu);
        }
        else
        {
            var allStudents = await _userRepo.GetByRoleAsync(UserRole.Student);
            targets.AddRange(allStudents.OfType<StudentUser>());
        }

        if (targets.Count == 0)
            return ApiResponse<int>.Fail("Không tìm thấy sinh viên mục tiêu để tạo khoản thu.");

        foreach (var s in targets)
        {
            var fee = new TuitionFee(s.Id, s.StudentCode, s.FullName, dto.Semester, dto.Title, dto.Description, dto.Amount, dto.DueDate);
            await _tuitionRepo.AddAsync(fee);
            await _notifRepo.AddAsync(new Notification(s.Id, $"Thông báo học phí mới: {dto.Title}",
                $"Khoản thu {dto.Amount:N0} VNĐ (Hạn đóng: {dto.DueDate:dd/MM/yyyy}). Vui lòng kiểm tra mục Học phí & Công nợ.", "Finance"));
        }

        return ApiResponse<int>.Ok(targets.Count, $"Đã tạo khoản học phí cho {targets.Count} sinh viên.");
    }

    public async Task<ApiResponse<TuitionFeeDto>> PayTuitionAsync(Guid tuitionId, Guid actorId, bool isAdmin, PayTuitionDto dto)
    {
        var fee = await _tuitionRepo.GetByIdAsync(tuitionId);
        if (fee == null)
            return ApiResponse<TuitionFeeDto>.Fail("Không tìm thấy khoản học phí.");

        if (!isAdmin && fee.StudentId != actorId)
            return ApiResponse<TuitionFeeDto>.Fail("Bạn không có quyền thanh toán khoản phí của sinh viên khác.");

        if (fee.Status == "Paid")
            return ApiResponse<TuitionFeeDto>.Fail("Khoản học phí này đã được thanh toán trước đó.");

        fee.PaidAmount = fee.Amount;
        fee.Status = "Paid";
        fee.PaidAt = DateTime.UtcNow;
        fee.TransactionCode = $"SIMS{DateTime.UtcNow:yyMMddHHmm}{Random.Shared.Next(100, 999)}";
        await _tuitionRepo.UpdateAsync(fee);

        await _notifRepo.AddAsync(new Notification(fee.StudentId, "Thanh toán học phí thành công",
            $"Bạn đã hoàn tất thanh toán '{fee.Title}' ({fee.Amount:N0} VNĐ). Mã giao dịch: {fee.TransactionCode}.", "Finance"));

        return ApiResponse<TuitionFeeDto>.Ok(MapToDto(fee), $"Thanh toán thành công! Mã biên lai: {fee.TransactionCode}");
    }

    private static TuitionFeeDto MapToDto(TuitionFee t)
    {
        var status = t.Status;
        if (status == "Unpaid" && t.DueDate < DateTime.UtcNow)
        {
            status = "Overdue";
        }
        return new TuitionFeeDto
        {
            Id = t.Id,
            StudentId = t.StudentId,
            StudentCode = t.StudentCode,
            StudentName = t.StudentName,
            Semester = t.Semester,
            Title = t.Title,
            Description = t.Description,
            Amount = t.Amount,
            PaidAmount = t.PaidAmount,
            DueDate = t.DueDate,
            Status = status,
            PaidAt = t.PaidAt,
            TransactionCode = t.TransactionCode
        };
    }
}

// =========================================================================
// 3. Course Material Service (Thư viện Tài liệu & Đề cương môn học - Real Files)
// =========================================================================
public interface ICourseMaterialService
{
    Task<ApiResponse<IReadOnlyList<CourseMaterialDto>>> GetAllAsync(Guid? courseId = null);
    Task<CourseMaterial?> GetEntityByIdAsync(Guid id);
    Task<ApiResponse<CourseMaterialDto>> CreateAsync(Guid uploaderId, string uploaderName, CreateCourseMaterialDto dto);
    Task<ApiResponse<CourseMaterialDto>> CreateWithFileAsync(Guid uploaderId, string uploaderName, Guid courseId,
        string title, string category, string description, string fileName, string storedFileName, string contentType, long fileSizeBytes);
    Task<ApiResponse<bool>> DeleteAsync(Guid id, string? uploadRoot = null);
}

public class CourseMaterialService : ICourseMaterialService
{
    private readonly ICourseMaterialRepository _materialRepo;
    private readonly ICourseRepository _courseRepo;

    public CourseMaterialService(ICourseMaterialRepository materialRepo, ICourseRepository courseRepo)
    {
        _materialRepo = materialRepo;
        _courseRepo = courseRepo;
    }

    public async Task<ApiResponse<IReadOnlyList<CourseMaterialDto>>> GetAllAsync(Guid? courseId = null)
    {
        var items = courseId.HasValue
            ? await _materialRepo.GetByCourseIdAsync(courseId.Value)
            : await _materialRepo.GetAllAsync();

        var dtos = items.Select(MapToDto).ToList();
        return ApiResponse<IReadOnlyList<CourseMaterialDto>>.Ok(dtos);
    }

    public Task<CourseMaterial?> GetEntityByIdAsync(Guid id) => _materialRepo.GetByIdAsync(id);

    public async Task<ApiResponse<CourseMaterialDto>> CreateAsync(Guid uploaderId, string uploaderName, CreateCourseMaterialDto dto)
    {
        var course = await _courseRepo.GetByIdAsync(dto.CourseId);
        if (course == null)
            return ApiResponse<CourseMaterialDto>.Fail("Không tìm thấy môn học.");

        var item = new CourseMaterial(
            course.Id, course.CourseCode, course.Title,
            dto.Title, dto.Category, dto.Description, dto.FileUrl, uploaderId, uploaderName);

        await _materialRepo.AddAsync(item);
        return ApiResponse<CourseMaterialDto>.Ok(MapToDto(item), "Đăng tải tài liệu học tập thành công.");
    }

    public async Task<ApiResponse<CourseMaterialDto>> CreateWithFileAsync(
        Guid uploaderId, string uploaderName, Guid courseId,
        string title, string category, string description,
        string fileName, string storedFileName, string contentType, long fileSizeBytes)
    {
        var course = await _courseRepo.GetByIdAsync(courseId);
        if (course == null)
            return ApiResponse<CourseMaterialDto>.Fail("Không tìm thấy môn học.");

        var item = new CourseMaterial(
            course.Id, course.CourseCode, course.Title,
            title, category, description, $"/uploads/materials/{storedFileName}",
            uploaderId, uploaderName, fileName, storedFileName, contentType, fileSizeBytes);

        await _materialRepo.AddAsync(item);
        return ApiResponse<CourseMaterialDto>.Ok(MapToDto(item), $"Đã tải lên tệp '{fileName}' thành công.");
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id, string? uploadRoot = null)
    {
        var item = await _materialRepo.GetByIdAsync(id);
        if (item == null)
            return ApiResponse<bool>.Fail("Không tìm thấy tài liệu.");

        var removed = await _materialRepo.DeleteAsync(id);
        if (removed && !string.IsNullOrEmpty(uploadRoot) && !string.IsNullOrEmpty(item.StoredFileName))
        {
            var fullPath = Path.Combine(uploadRoot, item.StoredFileName);
            if (File.Exists(fullPath))
            {
                try { File.Delete(fullPath); } catch { /* ignore cleanup error */ }
            }
        }
        return ApiResponse<bool>.Ok(true, "Đã xóa tài liệu.");
    }

    private static CourseMaterialDto MapToDto(CourseMaterial m) => new()
    {
        Id = m.Id,
        CourseId = m.CourseId,
        CourseCode = m.CourseCode,
        CourseTitle = m.CourseTitle,
        Title = m.Title,
        Category = m.Category,
        Description = m.Description,
        FileUrl = m.FileUrl,
        FileName = m.FileName,
        ContentType = m.ContentType,
        FileSizeBytes = m.FileSizeBytes,
        IsLocalFile = !string.IsNullOrEmpty(m.StoredFileName),
        UploadedBy = m.UploadedBy,
        CreatedAt = m.CreatedAt
    };
}

// =========================================================================
// 4. Conduct Score Service (Điểm rèn luyện sinh viên)
// =========================================================================
public interface IConductScoreService
{
    Task<ApiResponse<IReadOnlyList<ConductScoreDto>>> GetAllAsync();
    Task<ApiResponse<IReadOnlyList<ConductScoreDto>>> GetByStudentAsync(Guid studentId);
    Task<ApiResponse<ConductScoreDto>> UpsertAsync(UpsertConductScoreDto dto, string updatedBy);
}

public class ConductScoreService : IConductScoreService
{
    private readonly IConductScoreRepository _conductRepo;
    private readonly IUserRepository _userRepo;
    private readonly INotificationRepository _notifRepo;

    public ConductScoreService(
        IConductScoreRepository conductRepo,
        IUserRepository userRepo,
        INotificationRepository notifRepo)
    {
        _conductRepo = conductRepo;
        _userRepo = userRepo;
        _notifRepo = notifRepo;
    }

    public async Task<ApiResponse<IReadOnlyList<ConductScoreDto>>> GetAllAsync()
    {
        var list = await _conductRepo.GetAllAsync();
        return ApiResponse<IReadOnlyList<ConductScoreDto>>.Ok(list.Select(MapToDto).ToList());
    }

    public async Task<ApiResponse<IReadOnlyList<ConductScoreDto>>> GetByStudentAsync(Guid studentId)
    {
        var list = await _conductRepo.GetByStudentIdAsync(studentId);
        return ApiResponse<IReadOnlyList<ConductScoreDto>>.Ok(list.Select(MapToDto).ToList());
    }

    public async Task<ApiResponse<ConductScoreDto>> UpsertAsync(UpsertConductScoreDto dto, string updatedBy)
    {
        var user = await _userRepo.GetByIdAsync(dto.StudentId);
        if (user is not StudentUser student)
            return ApiResponse<ConductScoreDto>.Fail("Không tìm thấy sinh viên.");

        var existing = await _conductRepo.GetByStudentAndSemesterAsync(student.Id, dto.Semester);
        if (existing != null)
        {
            existing.Score = Math.Clamp(dto.Score, 0, 100);
            existing.Rank = ConductScore.ComputeRank(existing.Score);
            existing.ActivitiesSummary = dto.ActivitiesSummary;
            existing.UpdatedBy = updatedBy;
            await _conductRepo.UpdateAsync(existing);
            return ApiResponse<ConductScoreDto>.Ok(MapToDto(existing), "Đã cập nhật điểm rèn luyện.");
        }

        var record = new ConductScore(student.Id, student.StudentCode, student.FullName, dto.Semester, dto.Score, dto.ActivitiesSummary, updatedBy);
        await _conductRepo.AddAsync(record);

        await _notifRepo.AddAsync(new Notification(student.Id, $"Cập nhật Điểm rèn luyện {dto.Semester}",
            $"Điểm rèn luyện học kỳ {dto.Semester}: {record.Score}/100 (Xếp loại: {record.Rank}).", "Academic"));

        return ApiResponse<ConductScoreDto>.Ok(MapToDto(record), "Đã lưu điểm rèn luyện mới.");
    }

    private static ConductScoreDto MapToDto(ConductScore c) => new()
    {
        Id = c.Id,
        StudentId = c.StudentId,
        StudentCode = c.StudentCode,
        StudentName = c.StudentName,
        Semester = c.Semester,
        Score = c.Score,
        Rank = c.Rank,
        ActivitiesSummary = c.ActivitiesSummary,
        UpdatedBy = c.UpdatedBy,
        UpdatedAt = c.UpdatedAt ?? c.CreatedAt
    };
}
