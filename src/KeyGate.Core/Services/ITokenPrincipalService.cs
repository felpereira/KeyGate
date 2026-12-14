using System.Security.Claims;

namespace KeyGate.Core.Services;

/// <summary>A user token asked for at the authorization endpoint, with a code or with a refresh token.</summary>
public record UserTokenRequest(
    Guid UserId,
    string ClientId,
    IReadOnlyList<string> Scopes,
    DateTimeOffset AuthenticationTime,
    string SecurityStamp);

/// <summary>Either a principal to sign in or an OAuth error.</summary>
public record TokenDecision(ClaimsPrincipal? Principal, string? Error = null, string? ErrorDescription = null);

public interface ITokenPrincipalService
{
    Task<TokenDecision> IssueForUserAsync(UserTokenRequest request, CancellationToken cancellationToken);

    Task<TokenDecision> IssueForClientAsync(
        string clientId, IReadOnlyList<string> scopes, CancellationToken cancellationToken);
}
