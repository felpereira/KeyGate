using KeyGate.Core.Dtos;

namespace KeyGate.Core.Services;

public interface IClientService
{
    Task<CreatedClientResponse> CreateClientAsync(
        Guid applicationId, ClientDefinition definition, CancellationToken cancellationToken);

    Task<PagedResult<ClientResponse>> ListClientsAsync(PageRequest page, CancellationToken cancellationToken);

    Task<ClientResponse> FetchClientAsync(Guid clientId, CancellationToken cancellationToken);

    Task<ClientResponse> UpdateClientAsync(
        Guid clientId, UpdateClientRequest request, CancellationToken cancellationToken);

    /// <summary>Refuses the client at the OAuth endpoints and revokes what it was granted.</summary>
    Task DeactivateClientAsync(Guid clientId, CancellationToken cancellationToken);

    Task ActivateClientAsync(Guid clientId, CancellationToken cancellationToken);

    Task<ClientSecretResponse> RotateSecretAsync(Guid clientId, CancellationToken cancellationToken);
}
