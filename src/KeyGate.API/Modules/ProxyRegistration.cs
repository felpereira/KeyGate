using System.Net;
using KeyGate.Core.Settings;
using Microsoft.AspNetCore.HttpOverrides;

namespace KeyGate.API.Modules;

public static class ProxyRegistration
{
    /// <summary>
    /// Takes the client address and scheme from the headers of the listed proxies, and of nobody else. With no
    /// proxy listed the headers are ignored: the middleware would otherwise trust whoever sends them.
    /// </summary>
    public static IApplicationBuilder UseTrustedProxies(this IApplicationBuilder app, KeyGateOptions settings)
    {
        // Blank entries are dropped before the check: a list of blanks must not turn into "trust everybody".
        var trusted = settings.TrustedProxies.Where(entry => !string.IsNullOrWhiteSpace(entry)).ToList();
        if (trusted.Count == 0)
        {
            return app;
        }

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        };
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var entry in trusted)
        {
            // An address, or a network in CIDR notation.
            if (entry.Contains('/'))
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(entry));
            }
            else
            {
                options.KnownProxies.Add(IPAddress.Parse(entry));
            }
        }

        return app.UseForwardedHeaders(options);
    }
}
