using Microsoft.AspNetCore.Mvc.RazorPages;

namespace KeyGate.API.Security;

public static class FrameProtection
{
    /// <summary>The pages take credentials and confirmations, so no other site may frame them.</summary>
    public static IApplicationBuilder UseFrameProtection(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            if (context.GetEndpoint()?.Metadata.GetMetadata<PageActionDescriptor>() is not null)
            {
                context.Response.Headers.XFrameOptions = "DENY";
                context.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'";
            }

            return next(context);
        });
}
