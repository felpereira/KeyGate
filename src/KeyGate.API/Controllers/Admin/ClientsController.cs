using KeyGate.Core.Dtos;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace KeyGate.API.Controllers.Admin;

public class ClientsController(IClientService clients) : AdminController
{
    [HttpPost("applications/{id:guid}/clients")]
    public async Task<ActionResult<CreatedClientResponse>> CreateClientAsync(
        Guid id, ClientDefinition definition, CancellationToken cancellationToken)
    {
        var created = await clients.CreateClientAsync(id, definition, cancellationToken);
        return Created($"/api/admin/clients/{created.Client.Id}", created);
    }

    [HttpPost("clients/{id:guid}/rotate-secret")]
    public Task<ClientSecretResponse> RotateSecretAsync(Guid id, CancellationToken cancellationToken) =>
        clients.RotateSecretAsync(id, cancellationToken);
}
