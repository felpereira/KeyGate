using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using OpenIddict.Abstractions;

namespace KeyGate.Service;

public class ClientStatusService(
    IOpenIddictApplicationManager clientManager,
    IGenericRepository<Application> applications) : IClientStatusService
{
    public async Task<bool> IsClientActiveAsync(string clientId, CancellationToken cancellationToken)
    {
        if (await clientManager.FindByClientIdAsync(clientId, cancellationToken) is not KeyGateClient client)
        {
            return true;
        }

        var application = await applications.FetchByIdAsync(client.ApplicationId, cancellationToken);
        return !client.IsDisabled && application is { IsDisabled: false };
    }

    public async Task<bool> IsOriginAllowedAsync(string origin, CancellationToken cancellationToken)
    {
        var active = await applications.ListAsync(application => !application.IsDisabled, cancellationToken);
        var activeIds = active.Select(application => application.Id).ToHashSet();
        await foreach (var client in clientManager.ListAsync(null, null, cancellationToken))
        {
            if (client is not KeyGateClient { IsDisabled: false } candidate
                || !activeIds.Contains(candidate.ApplicationId))
            {
                continue;
            }

            var redirectUris = await clientManager.GetRedirectUrisAsync(candidate, cancellationToken);
            if (redirectUris.Any(uri => IsAtOrigin(uri, origin)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAtOrigin(string redirectUri, string origin) =>
        Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && string.Equals(uri.GetLeftPart(UriPartial.Authority), origin, StringComparison.OrdinalIgnoreCase);
}
