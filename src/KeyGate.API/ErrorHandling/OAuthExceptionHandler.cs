using Microsoft.AspNetCore.Diagnostics;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.API.ErrorHandling;

/// <summary>Keeps the OAuth and OpenID Connect error format when something unexpected happens there.</summary>
public class OAuthExceptionHandler(ILogger<OAuthExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var path = httpContext.ReadOriginalPath();
        if (!path.StartsWithSegments("/connect") && !path.StartsWithSegments("/.well-known"))
        {
            return false;
        }

        logger.RecordUnexpectedFailure(httpContext, exception);
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(
            new Dictionary<string, string>
            {
                [OpenIddictConstants.Parameters.Error] = Errors.ServerError,
                [OpenIddictConstants.Parameters.ErrorDescription] = "The request could not be processed."
            },
            cancellationToken);
        return true;
    }
}
