using System.Linq.Expressions;
using KeyGate.Core.Entities;

namespace KeyGate.Core.Repositories;

public interface IGenericRepository<T>
    where T : BaseEntity
{
    Task<T?> FetchByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<T?> FetchFirstAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken);

    Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken);

    Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken);

    Task AddAsync(T entity, CancellationToken cancellationToken);

    void Remove(T entity);
}
