using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Service;

/// <summary>What a client is allowed to do, translated into OpenIddict's permissions.</summary>
internal sealed record ClientShape(
    string ClientId,
    string DisplayName,
    bool IsConfidential,
    bool IsNative,
    IReadOnlyCollection<string> Flows,
    IReadOnlyCollection<string> RedirectUris,
    IReadOnlyCollection<string> PostLogoutRedirectUris,
    IReadOnlyCollection<string> ScopeKeys);

internal static class ClientDescriptors
{
    public static void ApplyShape(this OpenIddictApplicationDescriptor descriptor, ClientShape shape)
    {
        descriptor.ClientId = shape.ClientId;
        descriptor.DisplayName = shape.DisplayName;
        descriptor.ClientType = shape.IsConfidential ? ClientTypes.Confidential : ClientTypes.Public;
        descriptor.ApplicationType = shape.IsNative ? ApplicationTypes.Native : ApplicationTypes.Web;
        descriptor.ConsentType = ConsentTypes.Implicit;

        descriptor.RedirectUris.Clear();
        descriptor.RedirectUris.UnionWith(shape.RedirectUris.Select(uri => new Uri(uri)));
        descriptor.PostLogoutRedirectUris.Clear();
        descriptor.PostLogoutRedirectUris.UnionWith(shape.PostLogoutRedirectUris.Select(uri => new Uri(uri)));

        descriptor.Permissions.Clear();
        descriptor.Permissions.UnionWith(ListPermissions(shape));
        descriptor.Requirements.Clear();
        if (shape.Flows.Contains(GrantTypes.AuthorizationCode))
        {
            descriptor.Requirements.Add(Requirements.Features.ProofKeyForCodeExchange);
        }
    }

    /// <summary>The way back from <see cref="ApplyShape"/>; the secret is never read.</summary>
    public static ClientResponse ReadResponse(
        this OpenIddictApplicationDescriptor descriptor, KeyGateClient client, string ownKey)
    {
        string[] flows = [GrantTypes.AuthorizationCode, GrantTypes.RefreshToken, GrantTypes.ClientCredentials];
        var scopes = descriptor.Permissions
            .Where(permission => permission.StartsWith(Permissions.Prefixes.Scope, StringComparison.Ordinal))
            .Where(permission => permission is not (Permissions.Scopes.Email or Permissions.Scopes.Profile))
            .Select(permission => permission[Permissions.Prefixes.Scope.Length..]);

        return new ClientResponse(
            client.Id,
            client.ApplicationId,
            descriptor.ClientId!,
            descriptor.DisplayName!,
            descriptor.ClientType!,
            descriptor.ApplicationType!,
            [.. flows.Where(flow => descriptor.Permissions.Contains(Permissions.Prefixes.GrantType + flow))],
            ListValues(descriptor.RedirectUris),
            ListValues(descriptor.PostLogoutRedirectUris),
            [.. scopes.Where(key => key != ownKey).Order(StringComparer.Ordinal)],
            client.IsDisabled);
    }

    private static IReadOnlyList<string> ListValues(IEnumerable<Uri> uris) =>
        [.. uris.Select(uri => uri.OriginalString).Order(StringComparer.Ordinal)];

    private static IEnumerable<string> ListPermissions(ClientShape shape)
    {
        yield return Permissions.Endpoints.Token;
        foreach (var key in shape.ScopeKeys)
        {
            yield return Permissions.Prefixes.Scope + key;
        }

        if (shape.Flows.Contains(GrantTypes.AuthorizationCode))
        {
            yield return Permissions.Endpoints.Authorization;
            yield return Permissions.Endpoints.EndSession;
            yield return Permissions.GrantTypes.AuthorizationCode;
            yield return Permissions.ResponseTypes.Code;
            yield return Permissions.Scopes.Email;
            yield return Permissions.Scopes.Profile;
        }

        if (shape.Flows.Contains(GrantTypes.RefreshToken))
        {
            yield return Permissions.GrantTypes.RefreshToken;
        }

        if (shape.Flows.Contains(GrantTypes.ClientCredentials))
        {
            yield return Permissions.GrantTypes.ClientCredentials;
        }
    }
}
