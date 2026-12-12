namespace KeyGate.Core.Dtos;

/// <summary>A client as an administrator describes it.</summary>
public record ClientDefinition(
    string? ClientId,
    string? DisplayName,
    string? Type,
    string? ApplicationType,
    IReadOnlyList<string>? Flows,
    IReadOnlyList<string>? RedirectUris,
    IReadOnlyList<string>? PostLogoutRedirectUris,
    IReadOnlyList<string>? GrantedApplicationKeys);

/// <summary>What can change after creation: the client id, the type and the application cannot.</summary>
public record UpdateClientRequest(
    string? DisplayName,
    string? ApplicationType,
    IReadOnlyList<string>? Flows,
    IReadOnlyList<string>? RedirectUris,
    IReadOnlyList<string>? PostLogoutRedirectUris,
    IReadOnlyList<string>? GrantedApplicationKeys);

public record ClientResponse(
    Guid Id,
    Guid ApplicationId,
    string ClientId,
    string DisplayName,
    string Type,
    string ApplicationType,
    IReadOnlyList<string> Flows,
    IReadOnlyList<string> RedirectUris,
    IReadOnlyList<string> PostLogoutRedirectUris,
    IReadOnlyList<string> GrantedApplicationKeys,
    bool IsDisabled);

/// <summary>The only responses that ever carry a client secret.</summary>
public record CreatedClientResponse(ClientResponse Client, string? ClientSecret);

public record ClientSecretResponse(string ClientSecret);
