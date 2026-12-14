namespace KeyGate.Core.Repositories;

/// <summary>
/// Commits changes. A refused write surfaces as <see cref="Exceptions.PersistenceException"/> and a lost
/// concurrency race as <see cref="Exceptions.ConflictException"/>.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Forgets the loaded entities, so the next read sees the database again.</summary>
    void ClearChanges();

    /// <summary>Runs the operation in one transaction, including what UserManager and OpenIddict write.</summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken);
}
