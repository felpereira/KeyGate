using System.Security.Claims;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.API.Controllers.Connect;

public class AuthorizationController(
    ITokenPrincipalService tokens,
    IOptions<IdentityOptions> identityOptions) : ConnectController
{
    [HttpGet("~/connect/authorize")]
    [HttpPost("~/connect/authorize")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> AuthorizeAsync(CancellationToken cancellationToken)
    {
        var request = FetchOpenIddictRequest();
        var session = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        if (!session.Succeeded)
        {
            if (request.HasPromptValue(PromptValues.None))
            {
                return CreateError(Errors.LoginRequired, "The user is not signed in.");
            }

            return Challenge(
                new AuthenticationProperties { RedirectUri = Request.PathBase + Request.Path + Request.QueryString },
                IdentityConstants.ApplicationScheme);
        }

        var claimTypes = identityOptions.Value.ClaimsIdentity;
        var decision = await tokens.IssueForUserAsync(
            new UserTokenRequest(
                Guid.Parse(session.Principal.FindFirstValue(claimTypes.UserIdClaimType)!),
                request.ClientId!,
                [.. request.GetScopes()],
                SessionProperties.GetAuthenticationTime(session.Properties!),
                session.Principal.FindFirstValue(claimTypes.SecurityStampClaimType)!),
            cancellationToken);

        return CreateTokenResponse(decision);
    }
}
