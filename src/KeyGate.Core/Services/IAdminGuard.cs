namespace KeyGate.Core.Services;

public interface IAdminGuard
{
    /// <summary>
    /// Runs, in one transaction, a change that may reduce who can administer KeyGate, and undoes it with a
    /// conflict when no active administrator or no administrative client would be left.
    /// </summary>
    Task ExecuteGuardedAsync(Func<CancellationToken, Task> reduction, CancellationToken cancellationToken);
}
