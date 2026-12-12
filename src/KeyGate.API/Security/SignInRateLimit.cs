using System.Threading.RateLimiting;
using KeyGate.Core.Settings;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace KeyGate.API.Security;

public static class SignInRateLimit
{
    private const string SignInPage = "/Account/Login";

    /// <summary>
    /// A fixed window per client address on the submission of the sign-in form. The count is per instance, and
    /// a rejected request never reaches the password check.
    /// </summary>
    public static IServiceCollection AddSignInRateLimit(this IServiceCollection services, KeyGateOptions settings) =>
        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                await context.HttpContext.Response.WriteAsync(
                    "Muitas tentativas. Aguarde um minuto e tente de novo.", cancellationToken);
            };
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsSignInAttempt(context)
                    ? RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = settings.SignInAttemptsPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0
                        })
                    : RateLimitPartition.GetNoLimiter(""));
        });

    // Decided by the matched page, so no spelling of the URL slips past.
    private static bool IsSignInAttempt(HttpContext context) =>
        HttpMethods.IsPost(context.Request.Method)
        && context.GetEndpoint()?.Metadata.GetMetadata<PageActionDescriptor>()?.ViewEnginePath == SignInPage;
}
