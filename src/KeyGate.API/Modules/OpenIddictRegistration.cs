using System.Security.Cryptography.X509Certificates;
using KeyGate.API.Security;
using KeyGate.Core.Settings;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace KeyGate.API.Modules;

public static class OpenIddictRegistration
{
    public static IServiceCollection AddKeyGateOpenIddict(
        this IServiceCollection services, KeyGateOptions settings, bool isDevelopment)
    {
        services.AddOpenIddict()
            .AddKeyGateCore()
            .AddServer(server =>
            {
                ConfigureProtocol(server, settings);
                ConfigureKeys(server, settings.Certificates, isDevelopment);
                AddClientStatusChecks(server);
                AddReuseDetection(server);
                server.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    .EnableEndSessionEndpointPassthrough();
            })
            .AddValidation(validation =>
            {
                validation.UseLocalServer();
                validation.UseAspNetCore();
            });
        services.AddOptions<OpenIddictServerOptions>()
            .Configure<TimeProvider>((options, time) => options.TimeProvider = time);

        return services;
    }

    private static void ConfigureProtocol(OpenIddictServerBuilder server, KeyGateOptions settings)
    {
        server.SetAuthorizationEndpointUris("connect/authorize")
            .SetTokenEndpointUris("connect/token")
            .SetEndSessionEndpointUris("connect/logout");
        server.AllowAuthorizationCodeFlow()
            .AllowRefreshTokenFlow()
            .AllowClientCredentialsFlow()
            .RequireProofKeyForCodeExchange();
        server.RegisterScopes(Scopes.OpenId, Scopes.Email, Scopes.Profile, Scopes.OfflineAccess);
        server.DisableAccessTokenEncryption();
        server.SetAccessTokenLifetime(settings.AccessTokenLifetime)
            .SetRefreshTokenLifetime(settings.RefreshTokenLifetime)
            .SetRefreshTokenReuseLeeway(settings.RefreshTokenReuseLeeway);
        server.Configure(options => options.CodeChallengeMethods.Remove(CodeChallengeMethods.Plain));

        if (settings.Issuer is not null)
        {
            server.SetIssuer(settings.Issuer);
        }
    }

    private static void AddClientStatusChecks(OpenIddictServerBuilder server)
    {
        // Late enough to run after every built-in validation.
        const int order = int.MaxValue - 100_000;
        server.AddEventHandler<ValidateAuthorizationRequestContext>(
            handler => handler.UseScopedHandler<ClientStatusHandler>().SetOrder(order));
        server.AddEventHandler<ValidateTokenRequestContext>(
            handler => handler.UseScopedHandler<ClientStatusHandler>().SetOrder(order));
        server.AddEventHandler<ValidateEndSessionRequestContext>(
            handler => handler.UseScopedHandler<ClientStatusHandler>().SetOrder(order));
    }

    private static void AddReuseDetection(OpenIddictServerBuilder server) =>
        server.AddEventHandler<ValidateTokenContext>(handler => handler
            .UseScopedHandler<TokenReuseHandler>()
            .SetOrder(OpenIddictServerHandlers.Protection.ValidateTokenEntry.Descriptor.Order - 1));

    private static void ConfigureKeys(
        OpenIddictServerBuilder server, CertificateSettings certificates, bool isDevelopment)
    {
        if (isDevelopment && certificates.Signing.Length == 0 && certificates.Encryption.Length == 0)
        {
            server.AddDevelopmentSigningCertificate().AddDevelopmentEncryptionCertificate();
            return;
        }

        foreach (var file in certificates.Signing)
        {
            server.AddSigningCertificate(ReadCertificate(file));
        }

        foreach (var file in certificates.Encryption)
        {
            server.AddEncryptionCertificate(ReadCertificate(file));
        }
    }

    private static X509Certificate2 ReadCertificate(CertificateFile file) =>
        X509CertificateLoader.LoadPkcs12FromFile(file.Path, file.Password);
}
