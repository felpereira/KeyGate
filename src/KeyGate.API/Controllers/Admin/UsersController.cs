using KeyGate.Core.Dtos;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace KeyGate.API.Controllers.Admin;

public class UsersController(IUserService users, IUserRoleService userRoles, IUserAccessService access) : AdminController
{
    [HttpPost("users")]
    public async Task<ActionResult<UserResponse>> CreateUserAsync(
        CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await users.CreateUserAsync(request, cancellationToken);
        return Created($"/api/admin/users/{user.Id}", user);
    }

    [HttpGet("users")]
    public Task<PagedResult<UserResponse>> ListUsersAsync(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        users.ListUsersAsync(new PageRequest(page, pageSize), cancellationToken);

    [HttpGet("users/{id:guid}")]
    public Task<UserDetailResponse> FetchUserAsync(Guid id, CancellationToken cancellationToken) =>
        users.FetchUserAsync(id, cancellationToken);

    [HttpPut("users/{id:guid}")]
    public Task<UserResponse> UpdateUserAsync(
        Guid id, UpdateUserRequest request, CancellationToken cancellationToken) =>
        users.UpdateUserAsync(id, request, cancellationToken);

    [HttpPost("users/{id:guid}/deactivate")]
    public async Task<IActionResult> DeactivateUserAsync(Guid id, CancellationToken cancellationToken)
    {
        await access.DeactivateUserAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("users/{id:guid}/activate")]
    public async Task<IActionResult> ActivateUserAsync(Guid id, CancellationToken cancellationToken)
    {
        await access.ActivateUserAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("users/{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPasswordAsync(
        Guid id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await access.ResetPasswordAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpPut("users/{id:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> AssignRoleAsync(Guid id, Guid roleId, CancellationToken cancellationToken)
    {
        await userRoles.AssignRoleAsync(id, roleId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("users/{id:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> RemoveRoleAsync(Guid id, Guid roleId, CancellationToken cancellationToken)
    {
        await userRoles.RemoveRoleAsync(id, roleId, cancellationToken);
        return NoContent();
    }
}
