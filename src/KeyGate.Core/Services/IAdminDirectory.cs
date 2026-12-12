namespace KeyGate.Core.Services;

/// <summary>Who administers KeyGate: active users holding the admin role of the reserved application.</summary>
public interface IAdminDirectory
{
    Task<IReadOnlyList<Guid>> ListActiveAdminIdsAsync(CancellationToken cancellationToken);

    Task<bool> IsActiveAdminAsync(Guid userId, CancellationToken cancellationToken);
}
