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
    IValidator<ClientDefinition> validator,
    IUnitOfWork unitOfWork) : IClientService
{
    public async Task<CreatedClientResponse> CreateClientAsync(
        Guid applicationId, ClientDefinition definition, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(definition, cancellationToken);
        var application = await applications.FetchByIdAsync(applicationId, cancellationToken)
            ?? throw new ResourceNotFoundException("application");
        var descriptor = await BuildDescriptorAsync(definition, application, cancellationToken);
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

        return new CreatedClientResponse(
            await ReadClientAsync(client, application, cancellationToken), secret);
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

    private async Task<OpenIddictApplicationDescriptor> BuildDescriptorAsync(
        ClientDefinition definition, Application application, CancellationToken cancellationToken)
    {
        var granted = (definition.GrantedApplicationKeys ?? []).Distinct().ToList();
        var known = await applications.ListAsync(other => granted.Contains(other.Key), cancellationToken);
        if (known.Count != granted.Count)
        {
            throw new ValidationException(
                [new ValidationFailure(nameof(definition.GrantedApplicationKeys), "Unknown application key.")]);
        }

        var descriptor = new OpenIddictApplicationDescriptor();
        descriptor.ApplyShape(new ClientShape(
            definition.ClientId!,
            definition.DisplayName!,
            definition.Type == ClientTypes.Confidential,
            definition.ApplicationType == ApplicationTypes.Native,
            [.. definition.Flows!],
            [.. definition.RedirectUris ?? []],
            [.. definition.PostLogoutRedirectUris ?? []],
            [.. granted.Append(application.Key).Distinct()]));
        return descriptor;
    }

    private async Task<ClientResponse> ReadClientAsync(
        KeyGateClient client, Application application, CancellationToken cancellationToken)
    {
        var descriptor = new OpenIddictApplicationDescriptor();
        await clientManager.PopulateAsync(descriptor, client, cancellationToken);
        return descriptor.ReadResponse(client, application.Key);
    }

    private async Task<KeyGateClient> FindClientAsync(Guid clientId, CancellationToken cancellationToken) =>
        await clientManager.FindByIdAsync(clientId.ToString(), cancellationToken) as KeyGateClient
        ?? throw new ResourceNotFoundException("client");

    private async Task EnsureClientIdIsFreeAsync(string clientId, CancellationToken cancellationToken)
    {
        if (await clientManager.FindByClientIdAsync(clientId, cancellationToken) is not null)
        {
            throw new ConflictException("A client with this client id already exists.");
        }
    }

    private Task RecordAsync(string action, KeyGateClient client, CancellationToken cancellationToken) =>
        audit.RecordAsync(action, AuditTargets.Client, client.Id.ToString(), cancellationToken);
}
