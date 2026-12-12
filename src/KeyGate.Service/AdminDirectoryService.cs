using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Service;

public class AdminDirectoryService(
    UserManager<KeyGateUser> userManager,
    IOpenIddictApplicationManager clientManager,
    IGenericRepository<Application> applications,
    IGenericRepository<ApplicationRole> roles,
    IGenericRepository<UserRoleAssignment> assignments) : IAdminDirectory
{
    public async Task<IReadOnlyList<Guid>> ListActiveAdminIdsAsync(CancellationToken cancellationToken)
    {
        var keyGate = await applications.FetchFirstAsync(
            application => application.Key == Application.ReservedKey, cancellationToken);
        var role = keyGate is null
            ? null
            : await roles.FetchFirstAsync(
                candidate => candidate.ApplicationId == keyGate.Id && candidate.Name == Application.AdminRoleName,
                cancellationToken);
        if (role is null)
        {
            return [];
        }

        var assigned = await assignments.ListAsync(assignment => assignment.RoleId == role.Id, cancellationToken);
        var userIds = assigned.Select(assignment => assignment.UserId).ToList();
        return await userManager.Users
            .Where(user => userIds.Contains(user.Id) && !user.IsDisabled)
            .Select(user => user.Id)
            .MaterializeAsync(cancellationToken);
    }

    public async Task<bool> HasAdminClientAsync(CancellationToken cancellationToken)
    {
        var keyGate = await applications.FetchFirstAsync(
            application => application.Key == Application.ReservedKey, cancellationToken);
        await foreach (var client in clientManager.ListAsync(null, null, cancellationToken))
        {
            if (client is KeyGateClient { IsDisabled: false } candidate && candidate.ApplicationId == keyGate?.Id
                && await clientManager.HasPermissionAsync(
                    candidate, Permissions.GrantTypes.AuthorizationCode, cancellationToken)
                && !(await clientManager.GetRedirectUrisAsync(candidate, cancellationToken)).IsEmpty)
            {
                return true;
            }
        }

        return false;
    }

    public async Task<bool> IsActiveAdminAsync(Guid userId, CancellationToken cancellationToken) =>
        (await ListActiveAdminIdsAsync(cancellationToken)).Contains(userId);
}
