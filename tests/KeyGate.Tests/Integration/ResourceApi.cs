using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

/// <summary>A .NET API that knows only KeyGate's URL: discovery and JWKS give it the rest.</summary>
internal static class ResourceApi
{
    public static async Task<WebApplication> StartAsync(KeyGateFactory keyGate, string audience)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.Authority = "https://localhost/";
            options.BackchannelHttpHandler = keyGate.Server.CreateHandler();
            options.Audience = audience;
            options.MapInboundClaims = false;
            options.TokenValidationParameters.ValidTypes = ["at+jwt"];
            options.TokenValidationParameters.RoleClaimType = "role";
        });
        builder.Services.AddAuthorization();

        var api = builder.Build();
        api.MapGet("/", () => Results.Ok()).RequireAuthorization();
        api.MapGet("/managers", () => Results.Ok()).RequireAuthorization(policy => policy.RequireRole("manager"));
        await api.StartAsync();
        return api;
    }
}
