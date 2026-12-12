namespace KeyGate.Core.Services;

/// <summary>Both operations are idempotent.</summary>
public interface IUserRoleService
{
    Task AssignRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken);

    Task RemoveRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken);
}
