using System.Collections.Concurrent;
using StudentManagement.Models.Entities;

namespace StudentManagement.Repositories;

/// <summary>
/// Generic In-Memory Thread-Safe Repository Implementation.
/// Can easily be substituted with an Entity Framework Core / SQL implementation (Liskov Substitution).
/// </summary>
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly ConcurrentDictionary<Guid, T> _storage = new();

    public Task<T?> GetByIdAsync(Guid id)
    {
        _storage.TryGetValue(id, out var entity);
        return Task.FromResult(entity);
    }

    public Task<IReadOnlyList<T>> GetAllAsync()
    {
        IReadOnlyList<T> list = _storage.Values.OrderByDescending(e => e.CreatedAt).ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<T>> FindAsync(Func<T, bool> predicate)
    {
        IReadOnlyList<T> list = _storage.Values.Where(predicate).ToList();
        return Task.FromResult(list);
    }

    public Task<T> AddAsync(T entity)
    {
        if (entity.Id == Guid.Empty)
        {
            entity.Id = Guid.NewGuid();
        }
        entity.CreatedAt = DateTime.UtcNow;
        _storage[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task<T> UpdateAsync(T entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _storage[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task<bool> DeleteAsync(Guid id)
    {
        var removed = _storage.TryRemove(id, out _);
        return Task.FromResult(removed);
    }
}
