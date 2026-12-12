using KeyGate.Core.Repositories;

namespace KeyGate.Tests.Integration;

/// <summary>Lets a competitor write after a service finished its checks and before its transaction starts.</summary>
internal sealed class RacingUnitOfWork(IUnitOfWork inner, Func<Task> competitor) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) => inner.SaveChangesAsync(cancellationToken);

    public void ClearChanges() => inner.ClearChanges();

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        await competitor();
        await inner.ExecuteInTransactionAsync(operation, cancellationToken);
    }
}
