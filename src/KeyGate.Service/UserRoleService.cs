using KeyGate.Core.Audit;
using KeyGate.Core.Entities;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

public class UserRoleService(
    UserManager<KeyGateUser> userManager,
    IGenericRepository<ApplicationRole> roles,
    IGenericRepository<UserRoleAssignment> assignments,
    IAuditService audit,
    IAdminGuard adminGuard,
    IUnitOfWork unitOfWork) : IUserRoleService
{
    public async Task AssignRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        await EnsureBothExistAsync(userId, roleId, cancellationToken);
        if (await FindAssignmentAsync(userId, roleId, cancellationToken) is not null)
        {
            return;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    await assignments.AddAsync(
                        new UserRoleAssignment { UserId = userId, RoleId = roleId }, token);
                    await audit.RecordAsync(AuditActions.RoleAssigned, AuditTargets.User, userId.ToString(), token);
                },
                cancellationToken);
        }
        catch (PersistenceException)
        {
            // A parallel request assigned it first, which is the state this one asked for.
            if (await FindAssignmentAsync(userId, roleId, cancellationToken) is null)
            {
                throw;
            }
        }
    }

    public async Task RemoveRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        await EnsureBothExistAsync(userId, roleId, cancellationToken);
        var assignment = await FindAssignmentAsync(userId, roleId, cancellationToken);
        if (assignment is null)
        {
            return;
        }

        await adminGuard.ExecuteGuardedAsync(
            async token =>
            {
                assignments.Remove(assignment);
                await audit.RecordAsync(AuditActions.RoleRemoved, AuditTargets.User, userId.ToString(), token);
            },
            cancellationToken);
    }

    private async Task EnsureBothExistAsync(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        if (await userManager.FindByIdAsync(userId.ToString()) is null)
        {
            throw new ResourceNotFoundException("user");
        }

        if (await roles.FetchByIdAsync(roleId, cancellationToken) is null)
        {
            throw new ResourceNotFoundException("role");
        }
    }

    private Task<UserRoleAssignment?> FindAssignmentAsync(
        Guid userId, Guid roleId, CancellationToken cancellationToken) =>
        assignments.FetchFirstAsync(
            assignment => assignment.UserId == userId && assignment.RoleId == roleId, cancellationToken);
}
