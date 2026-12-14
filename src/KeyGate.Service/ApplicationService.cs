using FluentValidation;
using KeyGate.Core.Audit;
using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Service.Mapping;
using OpenIddict.Abstractions;

namespace KeyGate.Service;

public class ApplicationService(
    IGenericRepository<Application> applications,
    IGenericRepository<ApplicationRole> roles,
    IOpenIddictScopeManager scopeManager,
    IOpenIddictApplicationManager clientManager,
    ISessionRevocationService revocation,
    IAuditService audit,
    IValidator<CreateApplicationRequest> createValidator,
    IValidator<UpdateApplicationRequest> updateValidator,
    IValidator<CreateRoleRequest> roleValidator,
    IValidator<PageRequest> pageValidator,
    IUnitOfWork unitOfWork,
    TimeProvider time) : IApplicationService
{
    public async Task<ApplicationResponse> CreateApplicationAsync(
        CreateApplicationRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureKeyIsFreeAsync(request.Key!, cancellationToken);

        var application = new Application
        {
            Key = request.Key!,
            Name = request.Name!,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime
        };
        await unitOfWork.ExecuteUniqueAsync(
            async token =>
            {
                await applications.AddAsync(application, token);
                var scope = new OpenIddictScopeDescriptor { Name = application.Key };
                scope.Resources.Add(application.Key);
                await scopeManager.CreateAsync(scope, token);
                await audit.RecordAsync(
                    AuditActions.ApplicationCreated, AuditTargets.Application, application.Id.ToString(), token);
            },
            () => EnsureKeyIsFreeAsync(application.Key, cancellationToken),
            cancellationToken);

        return ApplicationMapper.MapToResponse(application);
    }

    public async Task<PagedResult<ApplicationResponse>> ListApplicationsAsync(
        PageRequest page, CancellationToken cancellationToken)
    {
        await pageValidator.ValidateAndThrowAsync(page, cancellationToken);
        var all = await applications.ListAsync(_ => true, cancellationToken);
        var items = all.OrderBy(application => application.Key, StringComparer.Ordinal)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .Select(ApplicationMapper.MapToResponse);

        return new PagedResult<ApplicationResponse>([.. items], page.Page, page.PageSize, all.Count);
    }

    public async Task<ApplicationResponse> FetchApplicationAsync(
        Guid applicationId, CancellationToken cancellationToken) =>
        ApplicationMapper.MapToResponse(await FindApplicationAsync(applicationId, cancellationToken));

    public async Task<ApplicationResponse> RenameApplicationAsync(
        Guid applicationId, UpdateApplicationRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var application = await FindApplicationAsync(applicationId, cancellationToken);

        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                application.Name = request.Name!;
                await audit.RecordAsync(
                    AuditActions.ApplicationUpdated, AuditTargets.Application, application.Id.ToString(), token);
            },
            cancellationToken);

        return ApplicationMapper.MapToResponse(application);
    }

    public async Task DeactivateApplicationAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await FindApplicationAsync(applicationId, cancellationToken);
        if (application.Key == Application.ReservedKey)
        {
            throw new ConflictException("The KeyGate application cannot be deactivated.");
        }

        var clientIds = await ListClientIdsAsync(applicationId, cancellationToken);

        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                application.IsDisabled = true;
                foreach (var clientId in clientIds)
                {
                    await revocation.RevokeClientAsync(clientId, token);
                }

                await audit.RecordAsync(
                    AuditActions.ApplicationDeactivated, AuditTargets.Application, application.Id.ToString(), token);
            },
            cancellationToken);
    }

    public async Task ActivateApplicationAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await FindApplicationAsync(applicationId, cancellationToken);

        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                application.IsDisabled = false;
                await audit.RecordAsync(
                    AuditActions.ApplicationActivated, AuditTargets.Application, application.Id.ToString(), token);
            },
            cancellationToken);
    }

    public async Task DeleteRoleAsync(Guid roleId, CancellationToken cancellationToken)
    {
        var role = await roles.FetchByIdAsync(roleId, cancellationToken)
            ?? throw new ResourceNotFoundException("role");
        var application = await FindApplicationAsync(role.ApplicationId, cancellationToken);
        if (application.Key == Application.ReservedKey && role.Name == Application.AdminRoleName)
        {
            throw new ConflictException("The administrator role of KeyGate cannot be deleted.");
        }

        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                // The database removes the assignments together with the role.
                roles.Remove(role);
                await audit.RecordAsync(AuditActions.RoleDeleted, AuditTargets.Role, role.Id.ToString(), token);
            },
            cancellationToken);
    }

    public async Task<RoleResponse> CreateRoleAsync(
        Guid applicationId, CreateRoleRequest request, CancellationToken cancellationToken)
    {
        await roleValidator.ValidateAndThrowAsync(request, cancellationToken);
        await FindApplicationAsync(applicationId, cancellationToken);
        var role = new ApplicationRole
        {
            ApplicationId = applicationId,
            Name = request.Name!,
            NormalizedName = request.Name!.ToUpperInvariant()
        };
        await EnsureRoleIsFreeAsync(role, cancellationToken);

        await unitOfWork.ExecuteUniqueAsync(
            async token =>
            {
                await roles.AddAsync(role, token);
                await audit.RecordAsync(AuditActions.RoleCreated, AuditTargets.Role, role.Id.ToString(), token);
            },
            () => EnsureRoleIsFreeAsync(role, cancellationToken),
            cancellationToken);

        return ApplicationMapper.MapToResponse(role);
    }

    public async Task<IReadOnlyList<RoleResponse>> ListRolesAsync(
        Guid applicationId, CancellationToken cancellationToken)
    {
        await FindApplicationAsync(applicationId, cancellationToken);
        var owned = await roles.ListAsync(role => role.ApplicationId == applicationId, cancellationToken);

        return [.. owned.OrderBy(role => role.NormalizedName, StringComparer.Ordinal).Select(ApplicationMapper.MapToResponse)];
    }

    private async Task<List<Guid>> ListClientIdsAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var owned = new List<Guid>();
        await foreach (var client in clientManager.ListAsync(null, null, cancellationToken))
        {
            if (client is KeyGateClient found && found.ApplicationId == applicationId)
            {
                owned.Add(found.Id);
            }
        }

        return owned;
    }

    private async Task<Application> FindApplicationAsync(Guid applicationId, CancellationToken cancellationToken) =>
        await applications.FetchByIdAsync(applicationId, cancellationToken)
        ?? throw new ResourceNotFoundException("application");

    private async Task EnsureKeyIsFreeAsync(string key, CancellationToken cancellationToken)
    {
        if (await applications.CountAsync(application => application.Key == key, cancellationToken) > 0)
        {
            throw new ConflictException("An application with this key already exists.");
        }
    }

    private async Task EnsureRoleIsFreeAsync(ApplicationRole role, CancellationToken cancellationToken)
    {
        if (await roles.CountAsync(
                existing => existing.ApplicationId == role.ApplicationId
                    && existing.NormalizedName == role.NormalizedName,
                cancellationToken) > 0)
        {
            throw new ConflictException("The application already has a role with this name.");
        }
    }
}
