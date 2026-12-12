using System.Security.Claims;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.API.Controllers.Connect;

public class EndSessionController(
    ISessionRevocationService revocation,
    IAntiforgery antiforgery,
    IOptions<IdentityOptions> identityOptions) : ConnectController
{
    public const string ConfirmationField = "confirm";

    [HttpGet("~/connect/logout")]
    [HttpPost("~/connect/logout")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> EndSessionAsync(CancellationToken cancellationToken)
    {
        var request = FetchOpenIddictRequest();
        var hint = (await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme))
            .Principal;
        var hintUser = hint?.GetClaim(Claims.Subject);
        var clientId = hint?.GetAudiences().FirstOrDefault() ?? request.ClientId;

        var session = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        var sessionUser = session.Principal?.FindFirstValue(identityOptions.Value.ClaimsIdentity.UserIdClaimType);

        // Without the signed-in user's own ID token, any site could end the session: ask first.
        if (sessionUser is not null && sessionUser != hintUser && !await IsConfirmedAsync())
        {
            return AskForConfirmation();
        }

        var user = sessionUser ?? hintUser;
        if (user is not null && clientId is not null)
        {
            await revocation.RevokeUserAtClientAsync(Guid.Parse(user), clientId, cancellationToken);
        }

        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return SignOut(
            new AuthenticationProperties { RedirectUri = "/account/signed-out" },
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private async Task<bool> IsConfirmedAsync() =>
        HttpMethods.IsPost(Request.Method)
        && Request.HasFormContentType
        && Request.Form.ContainsKey(ConfirmationField)
        && await antiforgery.IsRequestValidAsync(HttpContext);

    private RedirectResult AskForConfirmation()
    {
        var parameters = HttpMethods.IsPost(Request.Method)
            ? Request.Form.Where(field => !field.Key.StartsWith("__", StringComparison.Ordinal))
            : Request.Query;
        return Redirect(QueryHelpers.AddQueryString("/account/logout", parameters));
    }
}
