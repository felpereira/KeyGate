using System.Linq.Expressions;
using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace KeyGate.Repository.Repositories;

public class GenericRepository<T>(KeyGateDbContext context) : IGenericRepository<T>
    where T : BaseEntity
{
    protected DbSet<T> Entities { get; } = context.Set<T>();

    public async Task<T?> FetchByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await Entities.FindAsync([id], cancellationToken);

    public Task<T?> FetchFirstAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken) =>
        Entities.FirstOrDefaultAsync(predicate, cancellationToken);

    public async Task<IReadOnlyList<T>> ListAsync(
        Expression<Func<T, bool>> predicate, CancellationToken cancellationToken) =>
        await Entities.Where(predicate).ToListAsync(cancellationToken);

    public Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken) =>
        Entities.CountAsync(predicate, cancellationToken);

    public async Task AddAsync(T entity, CancellationToken cancellationToken) =>
        await Entities.AddAsync(entity, cancellationToken);

    public void Remove(T entity) => Entities.Remove(entity);
}
