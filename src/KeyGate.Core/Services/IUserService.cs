using KeyGate.Core.Dtos;

namespace KeyGate.Core.Services;

public interface IUserService
{
    Task<UserResponse> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken);

    Task<PagedResult<UserResponse>> ListUsersAsync(PageRequest page, CancellationToken cancellationToken);

    Task<UserDetailResponse> FetchUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<UserResponse> UpdateUserAsync(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken);
}
