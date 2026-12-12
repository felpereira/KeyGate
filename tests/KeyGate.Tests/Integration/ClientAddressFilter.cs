using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace KeyGate.Tests.Integration;

/// <summary>The in-memory server has no network address; this one gives each request one.</summary>
internal sealed class ClientAddressFilter : IStartupFilter
{
    public const string Header = "X-Test-Client-Ip";
    public const string DefaultAddress = "203.0.113.7";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, proceed) =>
        {
            var address = context.Request.Headers[Header].FirstOrDefault() ?? DefaultAddress;
            context.Connection.RemoteIpAddress = IPAddress.Parse(address);
            return proceed(context);
        });
        next(app);
    };
}
