using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace KeyGate.Repository;

public class UnitOfWork(KeyGateDbContext context) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        TranslateFailuresAsync(() => context.SaveChangesAsync(cancellationToken));

    public void ClearChanges() => context.ChangeTracker.Clear();

    public Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation, CancellationToken cancellationToken) =>
        TranslateFailuresAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            await operation(cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });

    // Whatever failed, the tracked changes must not be saved by a later call.
    private async Task TranslateFailuresAsync(Func<Task> write)
    {
        try
        {
            await write();
        }
        catch (DbUpdateConcurrencyException)
        {
            context.ChangeTracker.Clear();
            throw new ConflictException("The data was changed by another operation. Try again.");
        }
        catch (DbUpdateException exception)
        {
            context.ChangeTracker.Clear();
            throw new PersistenceException(exception);
        }
        catch
        {
            context.ChangeTracker.Clear();
            throw;
        }
    }
}
