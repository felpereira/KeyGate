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
}
