using System.Net;
using KeyGate.Repository;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

public class DeploymentTests
{
    private const string Email = "ana@example.com";

    [Theory(DisplayName = "OPS-03 outside Development startup fails without certificates or a public issuer")]
    [InlineData("KeyGate:Issuer", "Issuer")]
    [InlineData("KeyGate:Certificates:Signing:0:Path", "Certificates:Signing")]
    [InlineData("KeyGate:Certificates:Encryption:0:Path", "Certificates:Encryption")]
    [InlineData("KeyGate:Certificates:DataProtection:0:Path", "Certificates:DataProtection")]
    public async Task RefuseToStart(string setting, string named)
    {
        await using var factory = new KeyGateFactory();
        foreach (var key in factory.Settings.Keys.ToList())
        {
            // Removes the whole entry, so a certificate is absent rather than pointing nowhere.
            if (key.StartsWith(setting.Replace(":0:Path", ":0:"), StringComparison.Ordinal))
            {
                factory.Settings.Remove(key);
            }
        }

        var failure = Assert.ThrowsAny<Exception>(factory.CreateBrowser);

        Assert.Contains(named, failure.Message, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "OPS-04 two instances on one database accept each other's cookie, code and token")]
    public async Task ShareKeysBetweenInstances()
    {
        await using var first = new KeyGateFactory();
        await using var second = first.CreateInstance();
        var sales = await first.CreateApplicationAsync("sales");
        await first.CreateClientAsync(sales, "spa");
        await first.CreateUserAsync(Email);
        var cookies = new CookieContainer();
        var onFirst = first.CreateDefaultClient(new Uri("https://localhost"), new CookieContainerHandler(cookies));
        var onSecond = second.CreateDefaultClient(new Uri("https://localhost"), new CookieContainerHandler(cookies));
        var pkce = Pkce.Create();
        var url = OAuthDriver.BuildAuthorizeUrl("spa", pkce, OAuthDriver.AllScopes);

        // The form is served by one instance and posted to the other: the antiforgery key is shared.
        var form = await onFirst.GetStringAsync("/account/login?returnUrl=" + Uri.EscapeDataString(url));
        var signedIn = await onSecond.PostAsync(
            "/account/login?returnUrl=" + Uri.EscapeDataString(url),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = Email,
                ["Password"] = KeyGateFactory.Password,
                ["__RequestVerificationToken"] = OAuthDriver.ReadAntiforgeryToken(form)
            }));
        var authorized = await onFirst.GetAsync(signedIn.Headers.Location);
        var code = OAuthDriver.ReadQuery(authorized.Headers.Location!, "code")!;
        var tokens = await OAuthDriver.ExchangeCodeAsync(onSecond, "spa", code, pkce.Verifier);
        var refreshed = await OAuthDriver.RefreshAsync(onFirst, "spa", tokens.RefreshToken!);
        var keys = await first.ExecuteScopeAsync(provider =>
            provider.GetRequiredService<KeyGateDbContext>().DataProtectionKeys.Select(key => key.Xml!).ToListAsync());

        Assert.Equal(HttpStatusCode.OK, tokens.Status);
        Assert.Equal(HttpStatusCode.OK, refreshed.Status);
        Assert.NotEmpty(keys);
        Assert.All(keys, xml => Assert.Contains("X509Certificate", xml, StringComparison.Ordinal));
    }
}
