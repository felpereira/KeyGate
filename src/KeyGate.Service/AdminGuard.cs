using KeyGate.Core.Entities;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;

namespace KeyGate.Service;

public class AdminGuard(
    IGenericRepository<Application> applications,
    IAdminDirectory admins,
    IUnitOfWork unitOfWork) : IAdminGuard
{
    public async Task ExecuteGuardedAsync(
        Func<CancellationToken, Task> reduction, CancellationToken cancellationToken)
    {
        // The version read here is what a competing reduction changes, which makes the slower one fail.
        var keyGate = await applications.FetchFirstAsync(
            application => application.Key == Application.ReservedKey, cancellationToken)
            ?? throw new InvalidOperationException("The reserved application is missing.");

        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                keyGate.Version = Guid.NewGuid();
                await unitOfWork.SaveChangesAsync(token);
                await reduction(token);
                await unitOfWork.SaveChangesAsync(token);
                await EnsureAdministrationRemainsAsync(token);
            },
            cancellationToken);
    }

    private async Task EnsureAdministrationRemainsAsync(CancellationToken cancellationToken)
    {
        if ((await admins.ListActiveAdminIdsAsync(cancellationToken)).Count == 0)
        {
            throw new ConflictException("KeyGate cannot be left without an active administrator.");
        }

        if (!await admins.HasAdminClientAsync(cancellationToken))
        {
            throw new ConflictException("KeyGate cannot be left without an administrative client.");
        }
    }
}
