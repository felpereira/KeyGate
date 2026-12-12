using KeyGate.Core.Services;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

namespace KeyGate.API.Controllers.Connect;

/// <summary>Shared plumbing of the OAuth endpoints, whose response format belongs to OpenIddict.</summary>
[ApiExplorerSettings(IgnoreApi = true)]
public abstract class ConnectController : ControllerBase
{
    protected OpenIddictRequest FetchOpenIddictRequest() =>
        HttpContext.GetOpenIddictServerRequest()
        ?? throw new InvalidOperationException("The request was not processed by OpenIddict.");

    protected IActionResult CreateError(string error, string? description) =>
        Forbid(
            new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
            }),
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

    protected IActionResult CreateTokenResponse(TokenDecision decision) =>
        decision.Principal is null
            ? CreateError(decision.Error!, decision.ErrorDescription)
            : SignIn(decision.Principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
}
