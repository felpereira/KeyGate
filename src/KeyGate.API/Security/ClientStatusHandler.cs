using KeyGate.Core.Services;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace KeyGate.API.Security;

/// <summary>
/// Refuses a deactivated client at every OAuth endpoint. It runs after the built-in validation, so the client
/// is already known and, on the token endpoint, authenticated.
/// </summary>
public class ClientStatusHandler(IClientStatusService clients) :
    IOpenIddictServerHandler<ValidateAuthorizationRequestContext>,
    IOpenIddictServerHandler<ValidateTokenRequestContext>,
    IOpenIddictServerHandler<ValidateEndSessionRequestContext>
{
    private const string Description = "The client is deactivated.";

    public async ValueTask HandleAsync(ValidateAuthorizationRequestContext context)
    {
        if (!await IsActiveAsync(context.ClientId, context.CancellationToken))
        {
            context.Reject(Errors.UnauthorizedClient, Description);
        }
    }

    public async ValueTask HandleAsync(ValidateTokenRequestContext context)
    {
        if (!await IsActiveAsync(context.ClientId, context.CancellationToken))
        {
            context.Reject(Errors.InvalidClient, Description);
        }
    }

    public async ValueTask HandleAsync(ValidateEndSessionRequestContext context)
    {
        // Logout may name the client only through the ID token it presents.
        var clientIds = context.IdentityTokenHintPrincipal?.GetAudiences().ToList() ?? [];
        if (context.ClientId is { } named)
        {
            clientIds.Add(named);
        }

        foreach (var clientId in clientIds)
        {
            if (!await IsActiveAsync(clientId, context.CancellationToken))
            {
                context.Reject(Errors.UnauthorizedClient, Description);
                return;
            }
        }
    }

    private async Task<bool> IsActiveAsync(string? clientId, CancellationToken cancellationToken) =>
        clientId is null || await clients.IsClientActiveAsync(clientId, cancellationToken);
}
