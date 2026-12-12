using KeyGate.Core.Dtos;

namespace KeyGate.Core.Services;

public interface IClientService
{
    Task<CreatedClientResponse> CreateClientAsync(
        Guid applicationId, ClientDefinition definition, CancellationToken cancellationToken);

    Task<ClientSecretResponse> RotateSecretAsync(Guid clientId, CancellationToken cancellationToken);
}
