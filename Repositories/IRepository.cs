using StudentManagement.Models.Entities;

namespace StudentManagement.Repositories;

/// <summary>
/// Generic Repository Interface (Repository Pattern)
/// Adheres to Interface Segregation Principle & Dependency Inversion Principle.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<IReadOnlyList<T>> FindAsync(Func<T, bool> predicate);
    Task<T> AddAsync(T entity);
    Task<T> UpdateAsync(T entity);
    Task<bool> DeleteAsync(Guid id);
}
