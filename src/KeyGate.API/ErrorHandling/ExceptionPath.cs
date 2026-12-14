using Microsoft.AspNetCore.Diagnostics;

namespace KeyGate.API.ErrorHandling;

internal static class ExceptionPath
{
    /// <summary>The path that failed: the middleware points the request at the error page before handling.</summary>
    public static PathString ReadOriginalPath(this HttpContext httpContext) =>
        httpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path ?? httpContext.Request.Path;
}
