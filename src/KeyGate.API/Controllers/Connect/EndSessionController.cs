using System.Security.Claims;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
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
        var isConfirmation = HttpMethods.IsPost(Request.Method)
            && Request.HasFormContentType
            && Request.Form.ContainsKey(ConfirmationField);
        if (isConfirmation && !await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest();
        }

        var request = FetchOpenIddictRequest();
        var hint = (await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme))
            .Principal;
        var hintUser = hint?.GetClaim(Claims.Subject);
        var clientId = hint?.GetAudiences().FirstOrDefault() ?? request.ClientId;

        var session = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        var sessionUser = session.Principal?.FindFirstValue(identityOptions.Value.ClaimsIdentity.UserIdClaimType);

        // A POST from another site arrives without the SameSite=Lax cookie even when there is a session. The
        // same request as a top-level GET carries it, so nothing is decided until then.
        if (sessionUser is null && HttpMethods.IsPost(Request.Method))
        {
            return Redirect(QueryHelpers.AddQueryString(Request.PathBase + Request.Path, ListParameters()));
        }

        // Without the signed-in user's own ID token, any site could end the session: ask first.
        if (sessionUser is not null && sessionUser != hintUser && !isConfirmation)
        {
            return Redirect(QueryHelpers.AddQueryString("/account/logout", ListParameters()));
        }

        var user = sessionUser ?? hintUser;
        if (user is not null && clientId is not null)
        {
            await revocation.RevokeUserAtClientAsync(Guid.Parse(user), clientId, cancellationToken);
        }

        // Never deletes a cookie the request did not show.
        if (sessionUser is not null)
        {
            await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }

        return SignOut(
            new AuthenticationProperties { RedirectUri = "/account/signed-out" },
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    // The request's parameters, without what only the confirmation form adds.
    private IEnumerable<KeyValuePair<string, StringValues>> ListParameters() =>
        HttpMethods.IsPost(Request.Method)
            ? Request.Form.Where(field =>
                !field.Key.StartsWith("__", StringComparison.Ordinal) && field.Key != ConfirmationField)
            : Request.Query;
}
