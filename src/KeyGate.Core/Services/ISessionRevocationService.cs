namespace KeyGate.Core.Services;

/// <summary>Revokes authorizations together with tokens, so a token issued in parallel dies too.</summary>
public interface ISessionRevocationService
{
    Task RevokeUserAsync(Guid userId, CancellationToken cancellationToken);

    Task RevokeClientAsync(Guid clientId, CancellationToken cancellationToken);

    Task RevokeUserAtClientAsync(Guid userId, string clientId, CancellationToken cancellationToken);
}
