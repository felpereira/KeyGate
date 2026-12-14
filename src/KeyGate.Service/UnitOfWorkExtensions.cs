using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using OpenIddict.Abstractions;

namespace KeyGate.Service;

internal static class UnitOfWorkExtensions
{
    /// <summary>
    /// Runs a write guarded by a unique index. A refusal is examined by <paramref name="checkStillFree"/>, which
    /// throws the conflict when a competitor took the value; otherwise the original failure surfaces.
    /// </summary>
    public static async Task ExecuteUniqueAsync(
        this IUnitOfWork unitOfWork,
        Func<CancellationToken, Task> operation,
        Func<Task> checkStillFree,
        CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(operation, cancellationToken);
        }
        catch (Exception exception)
            when (exception is PersistenceException or OpenIddictExceptions.ValidationException)
        {
            await checkStillFree();
            throw;
        }
    }
}
