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
