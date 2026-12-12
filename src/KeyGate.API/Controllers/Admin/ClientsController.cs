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

    [HttpGet("clients")]
    public Task<PagedResult<ClientResponse>> ListClientsAsync(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        clients.ListClientsAsync(new PageRequest(page, pageSize), cancellationToken);

    [HttpGet("clients/{id:guid}")]
    public Task<ClientResponse> FetchClientAsync(Guid id, CancellationToken cancellationToken) =>
        clients.FetchClientAsync(id, cancellationToken);

    [HttpPut("clients/{id:guid}")]
    public Task<ClientResponse> UpdateClientAsync(
        Guid id, UpdateClientRequest request, CancellationToken cancellationToken) =>
        clients.UpdateClientAsync(id, request, cancellationToken);

    [HttpPost("clients/{id:guid}/deactivate")]
    public async Task<IActionResult> DeactivateClientAsync(Guid id, CancellationToken cancellationToken)
    {
        await clients.DeactivateClientAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("clients/{id:guid}/activate")]
    public async Task<IActionResult> ActivateClientAsync(Guid id, CancellationToken cancellationToken)
    {
        await clients.ActivateClientAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("clients/{id:guid}/rotate-secret")]
    public Task<ClientSecretResponse> RotateSecretAsync(Guid id, CancellationToken cancellationToken) =>
        clients.RotateSecretAsync(id, cancellationToken);
}
