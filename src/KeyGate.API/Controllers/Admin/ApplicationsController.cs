using KeyGate.Core.Dtos;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace KeyGate.API.Controllers.Admin;

public class ApplicationsController(IApplicationService applications) : AdminController
{
    [HttpPost("applications")]
    public async Task<ActionResult<ApplicationResponse>> CreateApplicationAsync(
        CreateApplicationRequest request, CancellationToken cancellationToken)
    {
        var application = await applications.CreateApplicationAsync(request, cancellationToken);
        return Created($"/api/admin/applications/{application.Id}", application);
    }

    [HttpGet("applications")]
    public Task<PagedResult<ApplicationResponse>> ListApplicationsAsync(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        applications.ListApplicationsAsync(new PageRequest(page, pageSize), cancellationToken);

    [HttpGet("applications/{id:guid}")]
    public Task<ApplicationResponse> FetchApplicationAsync(Guid id, CancellationToken cancellationToken) =>
        applications.FetchApplicationAsync(id, cancellationToken);

    [HttpPut("applications/{id:guid}")]
    public Task<ApplicationResponse> RenameApplicationAsync(
        Guid id, UpdateApplicationRequest request, CancellationToken cancellationToken) =>
        applications.RenameApplicationAsync(id, request, cancellationToken);

    [HttpPost("applications/{id:guid}/deactivate")]
    public async Task<IActionResult> DeactivateApplicationAsync(Guid id, CancellationToken cancellationToken)
    {
        await applications.DeactivateApplicationAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("applications/{id:guid}/activate")]
    public async Task<IActionResult> ActivateApplicationAsync(Guid id, CancellationToken cancellationToken)
    {
        await applications.ActivateApplicationAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("roles/{id:guid}")]
    public async Task<IActionResult> DeleteRoleAsync(Guid id, CancellationToken cancellationToken)
    {
        await applications.DeleteRoleAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("applications/{id:guid}/roles")]
    public async Task<ActionResult<RoleResponse>> CreateRoleAsync(
        Guid id, CreateRoleRequest request, CancellationToken cancellationToken)
    {
        var role = await applications.CreateRoleAsync(id, request, cancellationToken);
        return Created($"/api/admin/roles/{role.Id}", role);
    }

    [HttpGet("applications/{id:guid}/roles")]
    public Task<IReadOnlyList<RoleResponse>> ListRolesAsync(Guid id, CancellationToken cancellationToken) =>
        applications.ListRolesAsync(id, cancellationToken);
}
