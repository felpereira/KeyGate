using KeyGate.Core.Services;
using Microsoft.AspNetCore.Cors.Infrastructure;

namespace KeyGate.API.Security;

/// <summary>CORS for the origins the registered clients live at, read per request so changes apply at once.</summary>
public class ClientOriginPolicyProvider(IClientStatusService clients) : ICorsPolicyProvider
{
    public async Task<CorsPolicy?> GetPolicyAsync(HttpContext context, string? policyName)
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (origin.Length == 0 || !await clients.IsOriginAllowedAsync(origin, context.RequestAborted))
        {
            return null;
        }

        // No credentials: browser clients send tokens, never the session cookie, across origins.
        return new CorsPolicyBuilder(origin).AllowAnyHeader().AllowAnyMethod().Build();
    }
}
