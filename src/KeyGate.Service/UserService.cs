using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Service.Mapping;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

public class UserService(UserManager<KeyGateUser> userManager, IUnitOfWork unitOfWork) : IUserService
{
    public async Task<UserResponse> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = new KeyGateUser
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName!,
            MustChangePassword = true
        };
        await unitOfWork.ExecuteInTransactionAsync(
            async _ => (await userManager.CreateAsync(user, request.TemporaryPassword!)).ThrowIfFailed(),
            cancellationToken);

        return UserMapper.MapToResponse(user);
    }
}
