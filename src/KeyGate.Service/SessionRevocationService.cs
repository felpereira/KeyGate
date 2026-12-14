using KeyGate.Core.Services;
using OpenIddict.Abstractions;

namespace KeyGate.Service;

public class SessionRevocationService(
    IOpenIddictApplicationManager clientManager,
    IOpenIddictAuthorizationManager authorizationManager,
    IOpenIddictTokenManager tokenManager) : ISessionRevocationService
{
    public async Task RevokeUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var subject = userId.ToString();
        await authorizationManager.RevokeBySubjectAsync(subject, cancellationToken);
        await tokenManager.RevokeBySubjectAsync(subject, cancellationToken);
    }

    public async Task RevokeClientAsync(Guid clientId, CancellationToken cancellationToken)
    {
        var id = clientId.ToString();
        await authorizationManager.RevokeByApplicationIdAsync(id, cancellationToken);
        await tokenManager.RevokeByApplicationIdAsync(id, cancellationToken);
    }

    public async Task RevokeUserAtClientAsync(Guid userId, string clientId, CancellationToken cancellationToken)
    {
        var client = await clientManager.FindByClientIdAsync(clientId, cancellationToken);
        if (client is null)
        {
            return;
        }

        // The revocation filters by the client's internal id, not by its client_id.
        var id = await clientManager.GetIdAsync(client, cancellationToken);
        var subject = userId.ToString();
        await authorizationManager.RevokeAsync(subject, id, null, null, cancellationToken);
        await tokenManager.RevokeAsync(subject, id, null, null, cancellationToken);
    }
}
