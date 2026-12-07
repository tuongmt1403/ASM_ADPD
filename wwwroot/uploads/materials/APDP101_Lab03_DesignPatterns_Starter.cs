// ============================================================================
// BTEC APDP101 - BÀI TẬP THỰC HÀNH LAB 03 (FULL RUNNABLE C# SOLUTION)
// Chủ đề: Áp dụng Factory Pattern, Generic Repository & Strategy Pattern (SOLID)
// Giảng viên: Dr. Alan Turing | Học kỳ Fall 2026
// Hướng dẫn: Copy mã nguồn này vào Program.cs của Console App (.NET 8/10) để chạy thử.
// ============================================================================

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Btec.Apdp101.Lab03;

// ============================================================================
// PHẦN 1: DOMAIN ENTITIES (Tuân thủ LSP - Liskov Substitution Principle)
// ============================================================================
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Student : BaseEntity
{
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string StudyStatus { get; set; } = "Active"; // Active, Suspended, Graduated
    public HashSet<string> PassedCourses { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class Course : BaseEntity
{
    public string CourseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int MaxCapacity { get; set; } = 30;
    public int CurrentEnrolled { get; set; } = 0;
    public List<string> Prerequisites { get; set; } = new();
}

// ============================================================================
// PHẦN 2: GENERIC REPOSITORY PATTERN (Tuân thủ DIP & SRP)
// ============================================================================
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task AddAsync(T entity);
}

public class InMemoryRepository<T> : IRepository<T> where T : BaseEntity
{
    private readonly ConcurrentDictionary<Guid, T> _store = new();

    public Task<T?> GetByIdAsync(Guid id) =>
        Task.FromResult(_store.TryGetValue(id, out var item) ? item : null);

    public Task<IReadOnlyList<T>> GetAllAsync() =>
        Task.FromResult<IReadOnlyList<T>>(_store.Values.ToList());

    public Task AddAsync(T entity)
    {
        _store[entity.Id] = entity;
        return Task.CompletedTask;
    }
}

// ============================================================================
// PHẦN 3: STRATEGY PATTERN CHO KIỂM TRA ĐIỀU KIỆN ĐĂNG KÝ MÔN (Tuân thủ OCP)
// ============================================================================
public interface IEnrollmentRuleStrategy
{
    string RuleName { get; }
    Task<(bool IsValid, string Message)> ValidateAsync(Student student, Course course);
}

public class ActiveStatusRule : IEnrollmentRuleStrategy
{
    public string RuleName => "StudentActiveStatusRule";

    public Task<(bool IsValid, string Message)> ValidateAsync(Student student, Course course)
    {
        if (!student.StudyStatus.Equals("Active", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult((false, $"Sinh viên {student.FullName} đang ở trạng thái '{student.StudyStatus}', không thể đăng ký."));
        return Task.FromResult((true, "OK"));
    }
}

public class CapacityRule : IEnrollmentRuleStrategy
{
    public string RuleName => "CourseCapacityRule";

    public Task<(bool IsValid, string Message)> ValidateAsync(Student student, Course course)
    {
        if (course.CurrentEnrolled >= course.MaxCapacity)
            return Task.FromResult((false, $"Lớp {course.CourseCode} đã hết chỗ ({course.CurrentEnrolled}/{course.MaxCapacity})."));
        return Task.FromResult((true, "OK"));
    }
}

public class PrerequisiteRule : IEnrollmentRuleStrategy
{
    public string RuleName => "CoursePrerequisiteRule";

    public Task<(bool IsValid, string Message)> ValidateAsync(Student student, Course course)
    {
        var missing = course.Prerequisites.Where(p => !student.PassedCourses.Contains(p)).ToList();
        if (missing.Count > 0)
            return Task.FromResult((false, $"Thiếu môn tiên quyết: {string.Join(", ", missing)} trước khi học {course.CourseCode}."));
        return Task.FromResult((true, "OK"));
    }
}

// ============================================================================
// PHẦN 4: VALIDATOR CONTEXT & CHẠY KIỂM THỬ (TEST HARNESS)
// ============================================================================
public class EnrollmentValidator
{
    private readonly IEnumerable<IEnrollmentRuleStrategy> _rules;

    public EnrollmentValidator(IEnumerable<IEnrollmentRuleStrategy> rules) => _rules = rules;

    public async Task<(bool Success, List<string> Errors)> ValidateAllAsync(Student student, Course course)
    {
        var errors = new List<string>();
        foreach (var rule in _rules)
        {
            var (ok, msg) = await rule.ValidateAsync(student, course);
            if (!ok) errors.Add($"[{rule.RuleName}] {msg}");
        }
        return (errors.Count == 0, errors);
    }
}

public static class Lab03DemoRunner
{
    public static async Task RunDemoAsync()
    {
        var rules = new IEnrollmentRuleStrategy[]
        {
            new ActiveStatusRule(),
            new CapacityRule(),
            new PrerequisiteRule()
        };
        var validator = new EnrollmentValidator(rules);

        var sv1 = new Student { StudentCode = "STU2026001", FullName = "Nguyen Van A", PassedCourses = { "PROG101" } };
        var sv2 = new Student { StudentCode = "STU2026002", FullName = "Tran Thi B" }; // Chưa qua PROG101
        var apdp = new Course { CourseCode = "APDP101", Title = "Design Patterns", MaxCapacity = 35, Prerequisites = { "PROG101" } };

        var r1 = await validator.ValidateAllAsync(sv1, apdp);
        Console.WriteLine($"SV1 đăng ký APDP101 => {(r1.Success ? "THÀNH CÔNG" : string.Join("; ", r1.Errors))}");

        var r2 = await validator.ValidateAllAsync(sv2, apdp);
        Console.WriteLine($"SV2 đăng ký APDP101 => {(r2.Success ? "THÀNH CÔNG" : string.Join("; ", r2.Errors))}");
    }
}