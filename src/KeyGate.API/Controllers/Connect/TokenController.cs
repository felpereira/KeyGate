using KeyGate.Core.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.API.Controllers.Connect;

public class TokenController(ITokenPrincipalService tokens) : ConnectController
{
    [HttpPost("~/connect/token")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> ExchangeAsync(CancellationToken cancellationToken)
    {
        var request = FetchOpenIddictRequest();
        if (request.IsClientCredentialsGrantType())
        {
            // OpenIddict has already authenticated the client and checked its permissions.
            return CreateTokenResponse(await tokens.IssueForClientAsync(
                request.ClientId!, [.. request.GetScopes()], cancellationToken));
        }

        return request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType()
            ? await ExchangeUserGrantAsync(request, cancellationToken)
            : CreateError(Errors.UnsupportedGrantType, "The grant type is not supported.");
    }

    // The principal stored in the code or refresh token is rebuilt, so status and roles are current.
    private async Task<IActionResult> ExchangeUserGrantAsync(
        OpenIddictRequest request, CancellationToken cancellationToken)
    {
        var grant = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        var principal = grant.Principal!;
        var decision = await tokens.IssueForUserAsync(
            new UserTokenRequest(
                Guid.Parse(principal.GetClaim(Claims.Subject)!),
                request.ClientId!,
                [.. principal.GetScopes()],
                SessionProperties.ParseUnixTime(principal.GetClaim(Claims.AuthenticationTime)!),
                principal.GetClaim(TokenClaims.SecurityStamp)!),
            cancellationToken);

        return CreateTokenResponse(decision);
    }
}
