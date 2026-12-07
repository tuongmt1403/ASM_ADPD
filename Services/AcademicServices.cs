using StudentManagement.Models.DTOs.Academic;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;

namespace StudentManagement.Services;

// =========================================================================
// 1. Major Service (Single Responsibility: Major management)
// =========================================================================
public interface IMajorService
{
    Task<ApiResponse<IReadOnlyList<MajorDto>>> GetAllAsync();
    Task<ApiResponse<MajorDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<MajorDto>> CreateAsync(CreateMajorDto dto);
    Task<ApiResponse<MajorDto>> UpdateAsync(Guid id, CreateMajorDto dto);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}

public class MajorService : IMajorService
{
    private readonly IMajorRepository _majorRepo;

    public MajorService(IMajorRepository majorRepo)
    {
        _majorRepo = majorRepo;
    }

    public async Task<ApiResponse<IReadOnlyList<MajorDto>>> GetAllAsync()
    {
        var list = await _majorRepo.GetAllAsync();
        var dtos = list.Select(m => new MajorDto
        {
            Id = m.Id,
            Code = m.Code,
            Name = m.Name,
            Description = m.Description,
            TotalCreditsRequired = m.TotalCreditsRequired
        }).ToList();
        return ApiResponse<IReadOnlyList<MajorDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<MajorDto>> GetByIdAsync(Guid id)
    {
        var m = await _majorRepo.GetByIdAsync(id);
        if (m == null) return ApiResponse<MajorDto>.Fail("Chuyên ngành không tồn tại.");
        return ApiResponse<MajorDto>.Ok(new MajorDto
        {
            Id = m.Id,
            Code = m.Code,
            Name = m.Name,
            Description = m.Description,
            TotalCreditsRequired = m.TotalCreditsRequired
        });
    }

    public async Task<ApiResponse<MajorDto>> CreateAsync(CreateMajorDto dto)
    {
        var existing = await _majorRepo.GetByCodeAsync(dto.Code);
        if (existing != null) return ApiResponse<MajorDto>.Fail($"Mã chuyên ngành '{dto.Code}' đã tồn tại.");

        var major = new Major(dto.Code.Trim().ToUpperInvariant(), dto.Name.Trim(), dto.Description?.Trim() ?? "", dto.TotalCreditsRequired);
        await _majorRepo.AddAsync(major);
        return ApiResponse<MajorDto>.Ok(new MajorDto
        {
            Id = major.Id,
            Code = major.Code,
            Name = major.Name,
            Description = major.Description,
            TotalCreditsRequired = major.TotalCreditsRequired
        }, "Tạo chuyên ngành thành công.");
    }

    public async Task<ApiResponse<MajorDto>> UpdateAsync(Guid id, CreateMajorDto dto)
    {
        var major = await _majorRepo.GetByIdAsync(id);
        if (major == null) return ApiResponse<MajorDto>.Fail("Chuyên ngành không tồn tại.");

        major.Name = dto.Name.Trim();
        major.Description = dto.Description?.Trim() ?? "";
        major.TotalCreditsRequired = dto.TotalCreditsRequired;
        major.UpdatedAt = DateTime.UtcNow;

        await _majorRepo.UpdateAsync(major);
        return ApiResponse<MajorDto>.Ok(new MajorDto
        {
            Id = major.Id,
            Code = major.Code,
            Name = major.Name,
            Description = major.Description,
            TotalCreditsRequired = major.TotalCreditsRequired
        }, "Cập nhật chuyên ngành thành công.");
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id)
    {
        var major = await _majorRepo.GetByIdAsync(id);
        if (major == null) return ApiResponse<bool>.Fail("Chuyên ngành không tồn tại.");

        await _majorRepo.DeleteAsync(id);
        return ApiResponse<bool>.Ok(true, "Xóa chuyên ngành thành công.");
    }
}

// =========================================================================
// 2. Class Section Service (Lớp học phần & Phân bổ)
// =========================================================================
public interface IClassSectionService
{
    Task<ApiResponse<IReadOnlyList<ClassSectionDto>>> GetAllAsync();
    Task<ApiResponse<IReadOnlyList<ClassSectionDto>>> GetByCourseAsync(Guid courseId);
    Task<ApiResponse<IReadOnlyList<ClassSectionDto>>> GetByInstructorAsync(Guid instructorId);
    Task<ApiResponse<ClassSectionDto>> CreateAsync(CreateClassSectionDto dto);
    Task<ApiResponse<ClassSectionDto>> AssignInstructorAsync(Guid sectionId, Guid instructorId);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}

public class ClassSectionService : IClassSectionService
{
    private readonly IClassSectionRepository _sectionRepo;
    private readonly ICourseRepository _courseRepo;
    private readonly IUserRepository _userRepo;

    public ClassSectionService(
        IClassSectionRepository sectionRepo,
        ICourseRepository courseRepo,
        IUserRepository userRepo)
    {
        _sectionRepo = sectionRepo;
        _courseRepo = courseRepo;
        _userRepo = userRepo;
    }

    public async Task<ApiResponse<IReadOnlyList<ClassSectionDto>>> GetAllAsync()
    {
        var list = await _sectionRepo.GetAllAsync();
        var dtos = list.Select(MapToDto).ToList();
        return ApiResponse<IReadOnlyList<ClassSectionDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<IReadOnlyList<ClassSectionDto>>> GetByCourseAsync(Guid courseId)
    {
        var list = await _sectionRepo.GetByCourseIdAsync(courseId);
        return ApiResponse<IReadOnlyList<ClassSectionDto>>.Ok(list.Select(MapToDto).ToList());
    }

    public async Task<ApiResponse<IReadOnlyList<ClassSectionDto>>> GetByInstructorAsync(Guid instructorId)
    {
        var list = await _sectionRepo.GetByInstructorIdAsync(instructorId);
        return ApiResponse<IReadOnlyList<ClassSectionDto>>.Ok(list.Select(MapToDto).ToList());
    }

    public async Task<ApiResponse<ClassSectionDto>> CreateAsync(CreateClassSectionDto dto)
    {
        var course = await _courseRepo.GetByIdAsync(dto.CourseId);
        if (course == null) return ApiResponse<ClassSectionDto>.Fail("Môn học không tồn tại.");

        var existing = await _sectionRepo.GetBySectionCodeAsync(dto.SectionCode);
        if (existing != null) return ApiResponse<ClassSectionDto>.Fail($"Lớp học phần '{dto.SectionCode}' đã tồn tại.");

        string? instructorName = null;
        if (dto.InstructorId.HasValue)
        {
            var inst = await _userRepo.GetByIdAsync(dto.InstructorId.Value);
            if (inst != null && inst.Role == UserRole.Instructor) instructorName = inst.FullName;
        }

        var sec = new ClassSection(
            sectionCode: dto.SectionCode.Trim().ToUpperInvariant(),
            courseId: course.Id,
            courseCode: course.CourseCode,
            courseTitle: course.Title,
            semester: dto.Semester ?? "Fall 2026",
            instructorId: dto.InstructorId,
            instructorName: instructorName,
            room: dto.Room ?? "P.302",
            shift: dto.Shift ?? "Ca 1 (07:30 - 09:30)",
            daysOfWeek: dto.DaysOfWeek ?? "Thứ 2, Thứ 5",
            maxCapacity: dto.MaxCapacity > 0 ? dto.MaxCapacity : 35
        );

        await _sectionRepo.AddAsync(sec);
        return ApiResponse<ClassSectionDto>.Ok(MapToDto(sec), $"Đã mở lớp học phần '{sec.SectionCode}' thành công.");
    }

    public async Task<ApiResponse<ClassSectionDto>> AssignInstructorAsync(Guid sectionId, Guid instructorId)
    {
        var sec = await _sectionRepo.GetByIdAsync(sectionId);
        if (sec == null) return ApiResponse<ClassSectionDto>.Fail("Lớp học phần không tồn tại.");

        var inst = await _userRepo.GetByIdAsync(instructorId);
        if (inst == null || inst.Role != UserRole.Instructor) return ApiResponse<ClassSectionDto>.Fail("Giảng viên không hợp lệ.");

        sec.InstructorId = inst.Id;
        sec.InstructorName = inst.FullName;
        sec.UpdatedAt = DateTime.UtcNow;
        await _sectionRepo.UpdateAsync(sec);

        return ApiResponse<ClassSectionDto>.Ok(MapToDto(sec), $"Đã phân công giảng viên {inst.FullName} cho lớp {sec.SectionCode}.");
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id)
    {
        var sec = await _sectionRepo.GetByIdAsync(id);
        if (sec == null) return ApiResponse<bool>.Fail("Lớp học phần không tồn tại.");

        if (sec.EnrolledCount > 0)
        {
            return ApiResponse<bool>.Fail($"Không thể xóa lớp {sec.SectionCode} vì đã có {sec.EnrolledCount} sinh viên ghi danh.");
        }

        await _sectionRepo.DeleteAsync(id);
        return ApiResponse<bool>.Ok(true, "Đã xóa lớp học phần.");
    }

    private static ClassSectionDto MapToDto(ClassSection s) => new ClassSectionDto
    {
        Id = s.Id,
        SectionCode = s.SectionCode,
        CourseId = s.CourseId,
        CourseCode = s.CourseCode,
        CourseTitle = s.CourseTitle,
        Semester = s.Semester,
        InstructorId = s.InstructorId,
        InstructorName = s.InstructorName,
        Room = s.Room,
        Shift = s.Shift,
        DaysOfWeek = s.DaysOfWeek,
        MaxCapacity = s.MaxCapacity,
        EnrolledCount = s.EnrolledCount,
        IsGradeLocked = s.IsGradeLocked
    };
}

// =========================================================================
// 3. Attendance Service (Điểm danh trực tuyến)
// =========================================================================
public interface IAttendanceService
{
    Task<ApiResponse<AttendanceSessionDto>> CreateSessionAsync(CreateAttendanceSessionDto dto, Guid instructorId);
    Task<ApiResponse<IReadOnlyList<AttendanceSessionDto>>> GetSessionsBySectionAsync(Guid sectionId);
    Task<ApiResponse<IReadOnlyList<AttendanceRecordItemDto>>> GetSessionRecordsAsync(Guid sessionId);
    Task<ApiResponse<bool>> SaveRecordsAsync(SaveAttendanceRecordsDto dto);
    Task<ApiResponse<IReadOnlyList<StudentAttendanceSummaryDto>>> GetSectionAttendanceSummaryAsync(Guid sectionId);
    Task<ApiResponse<IReadOnlyList<AttendanceRecord>>> GetStudentAttendanceAsync(Guid studentId);
    Task<ApiResponse<bool>> DeleteSessionAsync(Guid sessionId, Guid actorId, bool isAdmin);
}

public class AttendanceService : IAttendanceService
{
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly IClassSectionRepository _sectionRepo;
    private readonly IEnrollmentRepository _enrollmentRepo;

    public AttendanceService(
        IAttendanceRepository attendanceRepo,
        IClassSectionRepository sectionRepo,
        IEnrollmentRepository enrollmentRepo)
    {
        _attendanceRepo = attendanceRepo;
        _sectionRepo = sectionRepo;
        _enrollmentRepo = enrollmentRepo;
    }

    public async Task<ApiResponse<AttendanceSessionDto>> CreateSessionAsync(CreateAttendanceSessionDto dto, Guid instructorId)
    {
        var sec = await _sectionRepo.GetByIdAsync(dto.SectionId);
        if (sec == null) return ApiResponse<AttendanceSessionDto>.Fail("Lớp học phần không tồn tại.");

        var session = new AttendanceSession
        {
            SectionId = sec.Id,
            SectionCode = sec.SectionCode,
            Date = dto.Date,
            LessonNumber = dto.LessonNumber,
            Topic = dto.Topic ?? $"Buổi học số {dto.LessonNumber}",
            InstructorId = instructorId
        };

        await _attendanceRepo.CreateSessionAsync(session);

        // Pre-create attendance records for all enrolled students
        var enrollments = await _enrollmentRepo.GetAllAsync();
        var studentsInSec = enrollments.Where(e => e.SectionId == sec.Id || e.CourseId == sec.CourseId).ToList();

        var initialRecords = studentsInSec.Select(s => new AttendanceRecord
        {
            SessionId = session.Id,
            SectionId = sec.Id,
            StudentId = s.StudentId,
            StudentCode = s.StudentCode,
            StudentName = s.StudentName,
            Status = "Present",
            Date = dto.Date
        }).ToList();

        await _attendanceRepo.SaveRecordsAsync(session.Id, initialRecords);

        return ApiResponse<AttendanceSessionDto>.Ok(new AttendanceSessionDto
        {
            Id = session.Id,
            SectionId = session.SectionId,
            SectionCode = session.SectionCode,
            Date = session.Date,
            LessonNumber = session.LessonNumber,
            Topic = session.Topic,
            PresentCount = initialRecords.Count
        }, "Tạo phiên điểm danh thành công.");
    }

    public async Task<ApiResponse<IReadOnlyList<AttendanceSessionDto>>> GetSessionsBySectionAsync(Guid sectionId)
    {
        var sessions = await _attendanceRepo.GetSessionsBySectionAsync(sectionId);
        var dtos = new List<AttendanceSessionDto>();

        foreach (var s in sessions)
        {
            var records = await _attendanceRepo.GetRecordsBySessionAsync(s.Id);
            dtos.Add(new AttendanceSessionDto
            {
                Id = s.Id,
                SectionId = s.SectionId,
                SectionCode = s.SectionCode,
                Date = s.Date,
                LessonNumber = s.LessonNumber,
                Topic = s.Topic,
                PresentCount = records.Count(r => r.Status == "Present"),
                AbsentCount = records.Count(r => r.Status == "Absent"),
                LateCount = records.Count(r => r.Status == "Late")
            });
        }

        return ApiResponse<IReadOnlyList<AttendanceSessionDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<IReadOnlyList<AttendanceRecordItemDto>>> GetSessionRecordsAsync(Guid sessionId)
    {
        var records = await _attendanceRepo.GetRecordsBySessionAsync(sessionId);
        var dtos = records.Select(r => new AttendanceRecordItemDto
        {
            StudentId = r.StudentId,
            StudentCode = r.StudentCode,
            StudentName = r.StudentName,
            Status = r.Status,
            Remarks = r.Remarks
        }).ToList();
        return ApiResponse<IReadOnlyList<AttendanceRecordItemDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<bool>> SaveRecordsAsync(SaveAttendanceRecordsDto dto)
    {
        var session = await _attendanceRepo.GetSessionByIdAsync(dto.SessionId);
        if (session == null) return ApiResponse<bool>.Fail("Phiên điểm danh không tồn tại.");

        var records = dto.Records.Select(r => new AttendanceRecord
        {
            SessionId = dto.SessionId,
            SectionId = session.SectionId,
            StudentId = r.StudentId,
            StudentCode = r.StudentCode,
            StudentName = r.StudentName,
            Status = r.Status,
            Remarks = r.Remarks,
            Date = session.Date
        });

        await _attendanceRepo.SaveRecordsAsync(dto.SessionId, records);
        await SyncSectionAbsencesAsync(session.SectionId);
        return ApiResponse<bool>.Ok(true, "Đã lưu kết quả điểm danh thành công.");
    }

    public async Task<ApiResponse<bool>> DeleteSessionAsync(Guid sessionId, Guid actorId, bool isAdmin)
    {
        var session = await _attendanceRepo.GetSessionByIdAsync(sessionId);
        if (session == null)
            return ApiResponse<bool>.Fail("Phiên điểm danh không tồn tại hoặc đã bị hủy trước đó.");

        if (!isAdmin)
        {
            var sec = await _sectionRepo.GetByIdAsync(session.SectionId);
            if (session.InstructorId != actorId && (sec == null || sec.InstructorId != actorId))
                return ApiResponse<bool>.Fail("Bạn không có quyền hủy phiên điểm danh của lớp khác.");
        }

        var sectionId = session.SectionId;
        var deleted = await _attendanceRepo.DeleteSessionAsync(sessionId);
        if (!deleted)
            return ApiResponse<bool>.Fail("Không thể hủy phiên điểm danh.");

        await SyncSectionAbsencesAsync(sectionId);
        return ApiResponse<bool>.Ok(true, $"Đã hủy phiên điểm danh Buổi {session.LessonNumber} và cập nhật lại số buổi vắng của sinh viên.");
    }

    private async Task SyncSectionAbsencesAsync(Guid sectionId)
    {
        var records = await _attendanceRepo.GetRecordsBySectionAsync(sectionId);
        var enrollments = await _enrollmentRepo.GetAllAsync();
        var sectionEnrollments = enrollments.Where(e => e.SectionId == sectionId).ToList();

        foreach (var enr in sectionEnrollments)
        {
            enr.AbsencesCount = records.Count(r => r.StudentId == enr.StudentId && r.Status == "Absent");
            await _enrollmentRepo.UpdateAsync(enr);
        }
    }

    public async Task<ApiResponse<IReadOnlyList<StudentAttendanceSummaryDto>>> GetSectionAttendanceSummaryAsync(Guid sectionId)
    {
        var sessions = await _attendanceRepo.GetSessionsBySectionAsync(sectionId);
        var totalSessions = sessions.Count > 0 ? sessions.Count : 1;
        var records = await _attendanceRepo.GetRecordsBySectionAsync(sectionId);

        var enrollments = await _enrollmentRepo.GetAllAsync();
        var students = enrollments.Where(e => e.SectionId == sectionId).ToList();

        var summaries = new List<StudentAttendanceSummaryDto>();
        foreach (var s in students)
        {
            var stuRecords = records.Where(r => r.StudentId == s.StudentId).ToList();
            int absences = stuRecords.Count(r => r.Status == "Absent");
            double rate = Math.Round((double)absences / totalSessions * 100, 1);
            bool isBanned = rate > 20.0; // > 20% vắng mặt = cấm thi

            summaries.Add(new StudentAttendanceSummaryDto
            {
                StudentId = s.StudentId,
                StudentCode = s.StudentCode,
                StudentName = s.StudentName,
                TotalSessions = totalSessions,
                AbsencesCount = absences,
                AbsenceRate = rate,
                IsBannedFromExam = isBanned
            });
        }

        return ApiResponse<IReadOnlyList<StudentAttendanceSummaryDto>>.Ok(summaries);
    }

    public async Task<ApiResponse<IReadOnlyList<AttendanceRecord>>> GetStudentAttendanceAsync(Guid studentId)
    {
        var list = await _attendanceRepo.GetRecordsByStudentAsync(studentId);
        return ApiResponse<IReadOnlyList<AttendanceRecord>>.Ok(list);
    }
}

// =========================================================================
// 4. Student Request Service (Dịch vụ trực tuyến & Duyệt đơn)
// =========================================================================
public interface IStudentRequestService
{
    Task<ApiResponse<StudentRequestDto>> CreateRequestAsync(Guid studentId, CreateStudentRequestDto dto);
    Task<ApiResponse<IReadOnlyList<StudentRequestDto>>> GetMyRequestsAsync(Guid studentId);
    Task<ApiResponse<IReadOnlyList<StudentRequestDto>>> GetAllRequestsAsync(string? status);
    Task<ApiResponse<StudentRequestDto>> ReviewRequestAsync(Guid requestId, ReviewStudentRequestDto dto, Guid reviewerId, string reviewerName);
}

public class StudentRequestService : IStudentRequestService
{
    private readonly IStudentRequestRepository _requestRepo;
    private readonly IUserRepository _userRepo;
    private readonly INotificationRepository _notifRepo;

    public StudentRequestService(
        IStudentRequestRepository requestRepo,
        IUserRepository userRepo,
        INotificationRepository notifRepo)
    {
        _requestRepo = requestRepo;
        _userRepo = userRepo;
        _notifRepo = notifRepo;
    }

    public async Task<ApiResponse<StudentRequestDto>> CreateRequestAsync(Guid studentId, CreateStudentRequestDto dto)
    {
        var student = await _userRepo.GetByIdAsync(studentId);
        if (student == null) return ApiResponse<StudentRequestDto>.Fail("Sinh viên không tồn tại.");

        var studentCode = (student as StudentUser)?.StudentCode ?? "STU";

        var req = new StudentRequest
        {
            StudentId = student.Id,
            StudentCode = studentCode,
            StudentName = student.FullName,
            StudentEmail = student.Email,
            RequestType = dto.RequestType,
            Title = dto.Title.Trim(),
            Reason = dto.Reason.Trim(),
            Details = dto.Details?.Trim(),
            Status = "Pending"
        };

        await _requestRepo.AddAsync(req);

        // Notify admin
        await _notifRepo.AddAsync(new Notification(null, "Đơn trực tuyến mới", $"Sinh viên {student.FullName} đã gửi đơn: {req.Title}", "RequestUpdate", UserRole.Admin));

        return ApiResponse<StudentRequestDto>.Ok(MapToDto(req), "Đã gửi đơn yêu cầu thành công.");
    }

    public async Task<ApiResponse<IReadOnlyList<StudentRequestDto>>> GetMyRequestsAsync(Guid studentId)
    {
        var list = await _requestRepo.GetByStudentIdAsync(studentId);
        return ApiResponse<IReadOnlyList<StudentRequestDto>>.Ok(list.Select(MapToDto).ToList());
    }

    public async Task<ApiResponse<IReadOnlyList<StudentRequestDto>>> GetAllRequestsAsync(string? status)
    {
        IReadOnlyList<StudentRequest> list;
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            list = await _requestRepo.GetByStatusAsync(status);
        }
        else
        {
            list = await _requestRepo.GetAllAsync();
        }

        return ApiResponse<IReadOnlyList<StudentRequestDto>>.Ok(list.Select(MapToDto).ToList());
    }

    public async Task<ApiResponse<StudentRequestDto>> ReviewRequestAsync(Guid requestId, ReviewStudentRequestDto dto, Guid reviewerId, string reviewerName)
    {
        var req = await _requestRepo.GetByIdAsync(requestId);
        if (req == null) return ApiResponse<StudentRequestDto>.Fail("Đơn không tồn tại.");

        req.Status = dto.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase) ? "Approved" : "Rejected";
        req.AdminFeedback = dto.Feedback?.Trim();
        req.ReviewedBy = reviewerId;
        req.ReviewerName = reviewerName;
        req.ReviewedAt = DateTime.UtcNow;
        req.UpdatedAt = DateTime.UtcNow;

        await _requestRepo.UpdateAsync(req);

        // Notify student
        string statusText = req.Status == "Approved" ? "Đã duyệt" : "Từ chối";
        await _notifRepo.AddAsync(new Notification(req.StudentId, $"Đơn '{req.Title}' đã được xử lý", $"Kết quả: {statusText}. Phản hồi: {req.AdminFeedback ?? "Không có"}", "RequestUpdate"));

        return ApiResponse<StudentRequestDto>.Ok(MapToDto(req), $"Đã cập nhật trạng thái đơn thành: {statusText}");
    }

    private static StudentRequestDto MapToDto(StudentRequest r) => new StudentRequestDto
    {
        Id = r.Id,
        StudentId = r.StudentId,
        StudentCode = r.StudentCode,
        StudentName = r.StudentName,
        RequestType = r.RequestType,
        Title = r.Title,
        Reason = r.Reason,
        Details = r.Details,
        Status = r.Status,
        AdminFeedback = r.AdminFeedback,
        SubmittedAt = r.CreatedAt,
        ReviewedAt = r.ReviewedAt,
        ReviewerName = r.ReviewerName
    };
}

// =========================================================================
// 5. Notification & Announcement Service (Thông báo & Tin tức)
// =========================================================================
public interface INotificationService
{
    Task<ApiResponse<IReadOnlyList<NotificationDto>>> GetMyNotificationsAsync(Guid userId);
    Task<ApiResponse<bool>> MarkAsReadAsync(Guid notificationId);
    Task<ApiResponse<IReadOnlyList<AnnouncementDto>>> GetAnnouncementsAsync();
    Task<ApiResponse<AnnouncementDto>> CreateAnnouncementAsync(CreateAnnouncementDto dto, string authorName);
}

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notifRepo;
    private readonly IAnnouncementRepository _announcementRepo;

    public NotificationService(
        INotificationRepository notifRepo,
        IAnnouncementRepository announcementRepo)
    {
        _notifRepo = notifRepo;
        _announcementRepo = announcementRepo;
    }

    public async Task<ApiResponse<IReadOnlyList<NotificationDto>>> GetMyNotificationsAsync(Guid userId)
    {
        var list = await _notifRepo.GetForUserAsync(userId);
        var dtos = list.Select(n => new NotificationDto
        {
            Id = n.Id,
            Title = n.Title,
            Content = n.Content,
            Type = n.Type,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt
        }).ToList();
        return ApiResponse<IReadOnlyList<NotificationDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<bool>> MarkAsReadAsync(Guid notificationId)
    {
        await _notifRepo.MarkAsReadAsync(notificationId);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<IReadOnlyList<AnnouncementDto>>> GetAnnouncementsAsync()
    {
        var list = await _announcementRepo.GetPinnedAndRecentAsync(20);
        var dtos = list.Select(a => new AnnouncementDto
        {
            Id = a.Id,
            Title = a.Title,
            Content = a.Content,
            Category = a.Category,
            AuthorName = a.AuthorName,
            IsPinned = a.IsPinned,
            CreatedAt = a.CreatedAt
        }).ToList();
        return ApiResponse<IReadOnlyList<AnnouncementDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<AnnouncementDto>> CreateAnnouncementAsync(CreateAnnouncementDto dto, string authorName)
    {
        var a = new Announcement(dto.Title.Trim(), dto.Content.Trim(), dto.Category ?? "Academic", authorName ?? "Phòng Đào Tạo", dto.IsPinned);
        await _announcementRepo.AddAsync(a);
        return ApiResponse<AnnouncementDto>.Ok(new AnnouncementDto
        {
            Id = a.Id,
            Title = a.Title,
            Content = a.Content,
            Category = a.Category,
            AuthorName = a.AuthorName,
            IsPinned = a.IsPinned,
            CreatedAt = a.CreatedAt
        }, "Đã đăng thông báo lên bảng tin.");
    }
}
