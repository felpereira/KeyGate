using KeyGate.Core.Audit;
using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Service.Mapping;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

public class UserService(
    UserManager<KeyGateUser> userManager,
    IAuditService audit,
    IUnitOfWork unitOfWork) : IUserService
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
            async token =>
            {
                (await userManager.CreateAsync(user, request.TemporaryPassword!)).ThrowIfFailed();
                await audit.RecordAsync(AuditActions.UserCreated, AuditTargets.User, user.Id.ToString(), token);
            },
            cancellationToken);

        return UserMapper.MapToResponse(user);
    }
}
