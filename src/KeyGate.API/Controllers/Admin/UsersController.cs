using KeyGate.Core.Dtos;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace KeyGate.API.Controllers.Admin;

public class UsersController(IUserService users) : AdminController
{
    [HttpPost("users")]
    public async Task<ActionResult<UserResponse>> CreateUserAsync(
        CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await users.CreateUserAsync(request, cancellationToken);
        return Created($"/api/admin/users/{user.Id}", user);
    }
}
