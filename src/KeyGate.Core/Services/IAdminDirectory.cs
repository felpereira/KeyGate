namespace KeyGate.Core.Services;

/// <summary>Who administers KeyGate: active users holding the admin role of the reserved application.</summary>
public interface IAdminDirectory
{
    Task<IReadOnlyList<Guid>> ListActiveAdminIdsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Whether an administrator can still sign in somewhere: an active client of the reserved application, with
    /// the authorization code flow and a redirect URI.
    /// </summary>
    Task<bool> HasAdminClientAsync(CancellationToken cancellationToken);

    Task<bool> IsActiveAdminAsync(Guid userId, CancellationToken cancellationToken);
}
