using System.Security.Claims;
using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Core.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Service;

public class TokenPrincipalService(
    UserManager<KeyGateUser> userManager,
    IOpenIddictApplicationManager clientManager,
    IGenericRepository<Application> applications,
    IGenericRepository<ApplicationRole> roles,
    IGenericRepository<UserRoleAssignment> assignments,
    IOptions<KeyGateOptions> options) : ITokenPrincipalService
{
    private const string AuthenticationType = "KeyGate";

    public async Task<TokenDecision> IssueForUserAsync(UserTokenRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        var client = await clientManager.FindByClientIdAsync(request.ClientId, cancellationToken) as KeyGateClient;
        if (user is null || client is null)
        {
            return Reject(Errors.InvalidGrant, "The grant is no longer valid.");
        }

        var application = await applications.FetchByIdAsync(client.ApplicationId, cancellationToken)
            ?? throw new InvalidOperationException("A client without an application.");

        var identity = new ClaimsIdentity(AuthenticationType, Claims.Name, Claims.Role);
        identity.SetClaim(Claims.Subject, user.Id.ToString())
            .SetClaim(Claims.Email, user.Email)
            .SetClaim(Claims.Name, user.DisplayName)
            .SetClaim(Claims.AuthenticationTime, request.AuthenticationTime.ToUnixTimeSeconds())
            .SetClaim(TokenClaims.SecurityStamp, request.SecurityStamp)
            .SetClaims(Claims.Role, [.. await ListRoleNamesAsync(user.Id, application.Id, cancellationToken)]);

        identity.SetScopes(request.Scopes);
        identity.SetResources(application.Key);
        identity.SetRefreshTokenLifetime(options.Value.RefreshTokenLifetime);
        identity.SetDestinations(SelectDestinations);

        return new TokenDecision(new ClaimsPrincipal(identity));
    }

    private static TokenDecision Reject(string error, string description) => new(null, error, description);

    private async Task<IEnumerable<string>> ListRoleNamesAsync(
        Guid userId, Guid applicationId, CancellationToken cancellationToken)
    {
        var assigned = await assignments.ListAsync(assignment => assignment.UserId == userId, cancellationToken);
        var roleIds = assigned.Select(assignment => assignment.RoleId).ToList();
        var owned = await roles.ListAsync(
            role => role.ApplicationId == applicationId && roleIds.Contains(role.Id), cancellationToken);

        return owned.Select(role => role.Name);
    }

    private static IEnumerable<string> SelectDestinations(Claim claim) => claim.Type switch
    {
        Claims.Role => [Destinations.AccessToken],
        Claims.Subject => [Destinations.AccessToken, Destinations.IdentityToken],
        Claims.Email or Claims.Name or Claims.AuthenticationTime => [Destinations.IdentityToken],
        _ => []
    };
}
