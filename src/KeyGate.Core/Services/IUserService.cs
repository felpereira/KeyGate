using KeyGate.Core.Dtos;

namespace KeyGate.Core.Services;

public interface IUserService
{
    Task<UserResponse> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken);
}
