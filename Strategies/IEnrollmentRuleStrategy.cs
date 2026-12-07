using StudentManagement.Models.Entities;

namespace StudentManagement.Strategies;

public record EnrollmentValidationResult(bool IsValid, string? ErrorMessage = null);

/// <summary>
/// Strategy Pattern: Interface for enrollment business rule validation strategies.
/// Adheres to Open/Closed Principle: New validation strategies can be introduced without altering existing ones.
/// </summary>
public interface IEnrollmentRuleStrategy
{
    string RuleName { get; }
    Task<EnrollmentValidationResult> ValidateAsync(User student, Course course);
}
