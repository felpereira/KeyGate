using System.Buffers.Text;
using System.Security.Cryptography;
using FluentValidation;
using FluentValidation.Results;
using KeyGate.Core.Audit;
using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Service;

public class ClientService(
    IOpenIddictApplicationManager clientManager,
    IGenericRepository<Application> applications,
    IAuditService audit,
    IAdminGuard adminGuard,
    IValidator<ClientDefinition> validator,
    IValidator<PageRequest> pageValidator,
    ISessionRevocationService revocation,
    IUnitOfWork unitOfWork) : IClientService
{
    public async Task<CreatedClientResponse> CreateClientAsync(
        Guid applicationId, ClientDefinition definition, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(definition, cancellationToken);
        var application = await FindApplicationAsync(applicationId, cancellationToken);
        var descriptor = new OpenIddictApplicationDescriptor();
        descriptor.ApplyShape(await BuildShapeAsync(definition, application, cancellationToken));
        await EnsureClientIdIsFreeAsync(definition.ClientId!, cancellationToken);

        var client = new KeyGateClient { ApplicationId = application.Id };
        var secret = definition.Type == ClientTypes.Confidential ? CreateSecret() : null;
        await unitOfWork.ExecuteUniqueAsync(
            async token =>
            {
                await clientManager.PopulateAsync(client, descriptor, token);
                if (secret is null)
                {
                    await clientManager.CreateAsync(client, token);
                }
                else
                {
                    await clientManager.CreateAsync(client, secret, token);
                }

                await RecordAsync(AuditActions.ClientCreated, client, token);
            },
            () => EnsureClientIdIsFreeAsync(definition.ClientId!, cancellationToken),
            cancellationToken);

        return new CreatedClientResponse(await ReadClientAsync(client, cancellationToken), secret);
    }

    public async Task<PagedResult<ClientResponse>> ListClientsAsync(
        PageRequest page, CancellationToken cancellationToken)
    {
        await pageValidator.ValidateAndThrowAsync(page, cancellationToken);
        var total = await clientManager.CountAsync(cancellationToken);
        var found = new List<KeyGateClient>();
        var offset = (page.Page - 1) * page.PageSize;
        await foreach (var client in clientManager.ListAsync(page.PageSize, offset, cancellationToken))
        {
            found.Add((KeyGateClient)client);
        }

        var items = new List<ClientResponse>(found.Count);
        foreach (var client in found)
        {
            items.Add(await ReadClientAsync(client, cancellationToken));
        }

        return new PagedResult<ClientResponse>(items, page.Page, page.PageSize, (int)total);
    }

    public async Task<ClientResponse> FetchClientAsync(Guid clientId, CancellationToken cancellationToken) =>
        await ReadClientAsync(await FindClientAsync(clientId, cancellationToken), cancellationToken);

    public async Task<ClientResponse> UpdateClientAsync(
        Guid clientId, UpdateClientRequest request, CancellationToken cancellationToken)
    {
        var client = await FindClientAsync(clientId, cancellationToken);
        var definition = new ClientDefinition(
            client.ClientId, request.DisplayName, client.ClientType, request.ApplicationType, request.Flows,
            request.RedirectUris, request.PostLogoutRedirectUris, request.GrantedApplicationKeys);
        await validator.ValidateAndThrowAsync(definition, cancellationToken);
        var application = await FindApplicationAsync(client.ApplicationId, cancellationToken);
        var shape = await BuildShapeAsync(definition, application, cancellationToken);

        await adminGuard.ExecuteGuardedAsync(
            async token =>
            {
                // Populated first so that the stored secret hash survives the update untouched.
                var descriptor = new OpenIddictApplicationDescriptor();
                await clientManager.PopulateAsync(descriptor, client, token);
                descriptor.ApplyShape(shape);
                await clientManager.UpdateAsync(client, descriptor, token);
                await RecordAsync(AuditActions.ClientUpdated, client, token);
            },
            cancellationToken);

        return await ReadClientAsync(client, cancellationToken);
    }

    public async Task DeactivateClientAsync(Guid clientId, CancellationToken cancellationToken)
    {
        var client = await FindClientAsync(clientId, cancellationToken);
        await adminGuard.ExecuteGuardedAsync(
            async token =>
            {
                client.IsDisabled = true;
                await clientManager.UpdateAsync(client, token);
                await revocation.RevokeClientAsync(client.Id, token);
                await RecordAsync(AuditActions.ClientDeactivated, client, token);
            },
            cancellationToken);
    }

    public async Task ActivateClientAsync(Guid clientId, CancellationToken cancellationToken)
    {
        var client = await FindClientAsync(clientId, cancellationToken);
        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                client.IsDisabled = false;
                await clientManager.UpdateAsync(client, token);
                await RecordAsync(AuditActions.ClientActivated, client, token);
            },
            cancellationToken);
    }

    public async Task<ClientSecretResponse> RotateSecretAsync(Guid clientId, CancellationToken cancellationToken)
    {
        var client = await FindClientAsync(clientId, cancellationToken);
        if (client.ClientType != ClientTypes.Confidential)
        {
            throw new ValidationException(
                [new ValidationFailure("type", "A public client has no secret to rotate.")]);
        }

        var secret = CreateSecret();
        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                await clientManager.UpdateAsync(client, secret, token);
                await RecordAsync(AuditActions.ClientSecretRotated, client, token);
            },
            cancellationToken);

        return new ClientSecretResponse(secret);
    }

    private static string CreateSecret() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    private async Task<ClientShape> BuildShapeAsync(
        ClientDefinition definition, Application application, CancellationToken cancellationToken)
    {
        var granted = (definition.GrantedApplicationKeys ?? []).Distinct().ToList();
        var known = await applications.ListAsync(other => granted.Contains(other.Key), cancellationToken);
        if (known.Count != granted.Count)
        {
            throw new ValidationException(
                [new ValidationFailure(nameof(definition.GrantedApplicationKeys), "Unknown application key.")]);
        }

        return new ClientShape(
            definition.ClientId!,
            definition.DisplayName!,
            definition.Type == ClientTypes.Confidential,
            definition.ApplicationType == ApplicationTypes.Native,
            [.. definition.Flows!],
            [.. definition.RedirectUris ?? []],
            [.. definition.PostLogoutRedirectUris ?? []],
            [.. granted.Append(application.Key).Distinct()]);
    }

    private async Task<ClientResponse> ReadClientAsync(KeyGateClient client, CancellationToken cancellationToken)
    {
        var application = await FindApplicationAsync(client.ApplicationId, cancellationToken);
        var descriptor = new OpenIddictApplicationDescriptor();
        await clientManager.PopulateAsync(descriptor, client, cancellationToken);
        return descriptor.ReadResponse(client, application.Key);
    }

    private async Task<Application> FindApplicationAsync(Guid applicationId, CancellationToken cancellationToken) =>
        await applications.FetchByIdAsync(applicationId, cancellationToken)
        ?? throw new ResourceNotFoundException("application");

    private async Task<KeyGateClient> FindClientAsync(Guid clientId, CancellationToken cancellationToken) =>
        await clientManager.FindByIdAsync(clientId.ToString(), cancellationToken) as KeyGateClient
        ?? throw new ResourceNotFoundException("client");

    private async Task EnsureClientIdIsFreeAsync(string clientId, CancellationToken cancellationToken)
    {
        // Not FindByClientIdAsync: it compares case, the unique index of SQL Server does not.
        var normalized = clientId.ToUpperInvariant();
        var taken = await clientManager.CountAsync(
            clients => clients.OfType<KeyGateClient>().Where(client => client.ClientId!.ToUpper() == normalized),
            cancellationToken);
        if (taken > 0)
        {
            throw new ConflictException("A client with this client id already exists.");
        }
    }

    private Task RecordAsync(string action, KeyGateClient client, CancellationToken cancellationToken) =>
        audit.RecordAsync(action, AuditTargets.Client, client.Id.ToString(), cancellationToken);
}
