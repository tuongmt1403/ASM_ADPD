using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.DTOs.Enrollment;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;
using StudentManagement.Strategies;

namespace StudentManagement.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly IClassSectionRepository _sectionRepository;
    private readonly IEnrollmentValidator _validator;

    public EnrollmentService(
        IEnrollmentRepository enrollmentRepository,
        IUserRepository userRepository,
        ICourseRepository courseRepository,
        IClassSectionRepository sectionRepository,
        IEnrollmentValidator validator)
    {
        _enrollmentRepository = enrollmentRepository;
        _userRepository = userRepository;
        _courseRepository = courseRepository;
        _sectionRepository = sectionRepository;
        _validator = validator;
    }

    public async Task<ApiResponse<EnrollmentDto>> EnrollStudentAsync(EnrollStudentDto dto)
    {
        if (dto == null)
            return ApiResponse<EnrollmentDto>.Fail("Enrollment data is required.");

        var student = await _userRepository.GetByIdAsync(dto.StudentId);
        if (student == null)
        {
            return ApiResponse<EnrollmentDto>.Fail("Student not found.");
        }

        var course = await _courseRepository.GetByIdAsync(dto.CourseId);
        if (course == null)
        {
            return ApiResponse<EnrollmentDto>.Fail("Course not found.");
        }

        // Apply Strategy Pattern rules (eligibility, capacity, duplication, availability)
        var validation = await _validator.ValidateAllAsync(student, course);
        if (!validation.IsValid)
        {
            return ApiResponse<EnrollmentDto>.Fail(validation.ErrorMessage ?? "Enrollment validation failed.");
        }

        var studentCode = (student as StudentUser)?.StudentCode ?? "N/A";

        var enrollment = new Enrollment(
            studentId: student.Id,
            studentCode: studentCode,
            studentName: student.FullName,
            studentEmail: student.Email,
            courseId: course.Id,
            courseCode: course.CourseCode,
            courseTitle: course.Title,
            remarks: dto.Remarks
        );

        if (dto.SectionId.HasValue)
        {
            var section = await _sectionRepository.GetByIdAsync(dto.SectionId.Value);
            if (section != null)
            {
                enrollment.SectionId = section.Id;
                enrollment.SectionCode = section.SectionCode;
                enrollment.Shift = section.Shift;
                enrollment.Room = section.Room;
                enrollment.DaysOfWeek = section.DaysOfWeek;

                section.EnrolledCount++;
                await _sectionRepository.UpdateAsync(section);
            }
        }

        await _enrollmentRepository.AddAsync(enrollment);
        return ApiResponse<EnrollmentDto>.Ok(MapToDto(enrollment), $"Student '{student.FullName}' successfully enrolled into '{course.CourseCode} - {course.Title}'.");
    }

    public async Task<ApiResponse<IReadOnlyList<EnrollmentDto>>> GetAllEnrollmentsAsync()
    {
        var list = await _enrollmentRepository.GetAllAsync();
        var dtos = list.Select(MapToDto).ToList();
        return ApiResponse<IReadOnlyList<EnrollmentDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<IReadOnlyList<EnrollmentDto>>> GetEnrollmentsByStudentAsync(Guid studentId)
    {
        var list = await _enrollmentRepository.GetByStudentIdAsync(studentId);
        var dtos = list.Select(MapToDto).ToList();
        return ApiResponse<IReadOnlyList<EnrollmentDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<IReadOnlyList<EnrollmentDto>>> GetEnrollmentsByCourseAsync(Guid courseId)
    {
        var list = await _enrollmentRepository.GetByCourseIdAsync(courseId);
        var dtos = list.Select(MapToDto).ToList();
        return ApiResponse<IReadOnlyList<EnrollmentDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<IReadOnlyList<EnrollmentDto>>> GetEnrollmentsBySectionAsync(Guid sectionId)
    {
        var all = await _enrollmentRepository.GetAllAsync();
        var list = all.Where(e => e.SectionId == sectionId).Select(MapToDto).ToList();
        return ApiResponse<IReadOnlyList<EnrollmentDto>>.Ok(list);
    }

    public async Task<ApiResponse<EnrollmentDto>> UpdateGradeAsync(Guid enrollmentId, UpdateEnrollmentGradeDto dto)
    {
        var enrollment = await _enrollmentRepository.GetByIdAsync(enrollmentId);
        if (enrollment == null)
        {
            return ApiResponse<EnrollmentDto>.Fail("Enrollment record not found.");
        }

        if (enrollment.IsGradeLocked)
        {
            return ApiResponse<EnrollmentDto>.Fail("Bảng điểm của học phần này đã bị khóa. Vui lòng liên hệ Admin để mở khóa nếu cần sửa.");
        }

        if (dto.AttendanceScore.HasValue) enrollment.AttendanceScore = dto.AttendanceScore.Value;
        if (dto.AssignmentScore.HasValue) enrollment.AssignmentScore = dto.AssignmentScore.Value;
        if (dto.FinalExamScore.HasValue) enrollment.FinalExamScore = dto.FinalExamScore.Value;

        if (dto.Grade.HasValue)
        {
            enrollment.Grade = dto.Grade.Value;
            enrollment.TotalScore = dto.Grade.Value;
        }
        else if (enrollment.AttendanceScore.HasValue && enrollment.AssignmentScore.HasValue && enrollment.FinalExamScore.HasValue)
        {
            // Calculate TotalScore = Attendance*10% + Assignment*40% + FinalExam*50%
            double total = (enrollment.AttendanceScore.Value * 0.1) +
                           (enrollment.AssignmentScore.Value * 0.4) +
                           (enrollment.FinalExamScore.Value * 0.5);
            enrollment.TotalScore = Math.Round(total, 2);
            enrollment.Grade = Math.Round(total > 10.0 ? (total / 10.0) : total, 2);
        }

        // Determine Letter Grade (Support both standard 10-point scale and 100-point scale):
        // 10-point scale: Distinction >= 8.0, Merit >= 6.5, Pass >= 4.0 (chuẩn BTEC/ĐH), Fail < 4.0
        // 100-point scale: Distinction >= 80, Merit >= 65, Pass >= 40, Fail < 40
        if (enrollment.TotalScore.HasValue)
        {
            double s = enrollment.TotalScore.Value;
            double norm10 = s > 10.0 ? (s / 10.0) : s;

            if (norm10 >= 8.0)
            {
                enrollment.LetterGrade = "Distinction";
            }
            else if (norm10 >= 6.5)
            {
                enrollment.LetterGrade = "Merit";
            }
            else if (norm10 >= 4.0)
            {
                enrollment.LetterGrade = "Pass";
            }
            else
            {
                enrollment.LetterGrade = "Fail";
            }

            enrollment.Status = (enrollment.LetterGrade == "Fail") ? EnrollmentStatus.Failed : EnrollmentStatus.Completed;
        }

        if (dto.Remarks != null)
            enrollment.Remarks = dto.Remarks;

        await _enrollmentRepository.UpdateAsync(enrollment);
        return ApiResponse<EnrollmentDto>.Ok(MapToDto(enrollment), "Enrollment grade/status updated successfully.");
    }

    public async Task<ApiResponse<bool>> LockGradesAsync(Guid enrollmentId, bool isLocked)
    {
        var enrollment = await _enrollmentRepository.GetByIdAsync(enrollmentId);
        if (enrollment == null) return ApiResponse<bool>.Fail("Enrollment record not found.");

        enrollment.IsGradeLocked = isLocked;
        enrollment.UpdatedAt = DateTime.UtcNow;
        await _enrollmentRepository.UpdateAsync(enrollment);
        return ApiResponse<bool>.Ok(true, $"Bảng điểm đã {(isLocked ? "chốt khóa" : "mở khóa")} thành công.");
    }

    public async Task<ApiResponse<bool>> DropEnrollmentAsync(Guid enrollmentId)
    {
        var enrollment = await _enrollmentRepository.GetByIdAsync(enrollmentId);
        if (enrollment == null)
        {
            return ApiResponse<bool>.Fail("Enrollment record not found.");
        }

        enrollment.Status = EnrollmentStatus.Dropped;
        await _enrollmentRepository.UpdateAsync(enrollment);
        return ApiResponse<bool>.Ok(true, "Student dropped from course successfully.");
    }

    private static EnrollmentDto MapToDto(Enrollment e)
    {
        return new EnrollmentDto
        {
            Id = e.Id,
            StudentId = e.StudentId,
            StudentCode = e.StudentCode,
            StudentName = e.StudentName,
            StudentEmail = e.StudentEmail,
            CourseId = e.CourseId,
            CourseCode = e.CourseCode,
            CourseTitle = e.CourseTitle,
            SectionId = e.SectionId,
            SectionCode = e.SectionCode,
            Shift = e.Shift,
            Room = e.Room,
            DaysOfWeek = e.DaysOfWeek,
            EnrolledAt = e.EnrolledAt,
            Status = e.Status.ToString(),
            Grade = e.Grade,
            AttendanceScore = e.AttendanceScore,
            AssignmentScore = e.AssignmentScore,
            FinalExamScore = e.FinalExamScore,
            TotalScore = e.TotalScore,
            LetterGrade = e.LetterGrade,
            IsGradeLocked = e.IsGradeLocked,
            AbsencesCount = e.AbsencesCount,
            TotalSessions = e.TotalSessions,
            Remarks = e.Remarks
        };
    }
}
