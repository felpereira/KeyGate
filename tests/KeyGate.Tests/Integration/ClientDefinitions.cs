using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

internal static class ClientDefinitions
{
    public static ClientDefinition Spa(string clientId) => new(
        clientId, clientId, "public", "web", ["authorization_code", "refresh_token"],
        [KeyGateFactory.RedirectUri], [KeyGateFactory.PostLogoutRedirectUri], []);

    public static ClientDefinition Service(string clientId) => new(
        clientId, clientId, "confidential", "web", ["client_credentials"], [], [], []);
}
