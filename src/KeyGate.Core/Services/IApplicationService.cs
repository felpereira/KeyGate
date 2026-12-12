using KeyGate.Core.Dtos;

namespace KeyGate.Core.Services;

public interface IApplicationService
{
    Task<ApplicationResponse> CreateApplicationAsync(
        CreateApplicationRequest request, CancellationToken cancellationToken);

    Task<PagedResult<ApplicationResponse>> ListApplicationsAsync(
        PageRequest page, CancellationToken cancellationToken);

    Task<ApplicationResponse> FetchApplicationAsync(Guid applicationId, CancellationToken cancellationToken);

    Task<ApplicationResponse> RenameApplicationAsync(
        Guid applicationId, UpdateApplicationRequest request, CancellationToken cancellationToken);

    Task<RoleResponse> CreateRoleAsync(
        Guid applicationId, CreateRoleRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<RoleResponse>> ListRolesAsync(Guid applicationId, CancellationToken cancellationToken);
}
