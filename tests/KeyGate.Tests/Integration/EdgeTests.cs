using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

public sealed class EdgeTests : IAsyncLifetime
{
    private const string Email = "ana@example.com";
    private const string Proxy = "203.0.113.7";
    private const string Forwarded = "198.51.100.20";
    private const string Discovery = "/.well-known/openid-configuration";

    private readonly KeyGateFactory _factory = new();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private HttpClient CreateFrom(string address, string? forwardedFor = null)
    {
        var browser = _factory.CreateBrowser();
        browser.DefaultRequestHeaders.Add(ClientAddressFilter.Header, address);
        if (forwardedFor is not null)
        {
            browser.DefaultRequestHeaders.Add("X-Forwarded-For", forwardedFor);
        }

        return browser;
    }

    private static async Task<HttpStatusCode> SubmitAsync(HttpClient browser, string url, string password) =>
        (await OAuthDriver.SignInAsync(browser, url, Email, password)).StatusCode;

    private async Task<HttpStatusCode> ReadOverHttpAsync()
    {
        var client = _factory.CreateDefaultClient(new Uri("http://localhost"));
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        return (await client.GetAsync(Discovery)).StatusCode;
    }

    private async Task<string?> ReadAllowedOriginAsync(string origin)
    {
        var client = _factory.CreateBrowser();
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/connect/token");
        preflight.Headers.Add("Origin", origin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        var answer = await client.SendAsync(preflight);
        using var request = new HttpRequestMessage(HttpMethod.Get, Discovery);
        request.Headers.Add("Origin", origin);
        var actual = await client.SendAsync(request);

        var allowed = ReadHeader(answer, "Access-Control-Allow-Origin");
        Assert.Equal(allowed, ReadHeader(actual, "Access-Control-Allow-Origin"));
        Assert.Null(ReadHeader(answer, "Access-Control-Allow-Credentials"));
        return allowed;
    }

    private static string? ReadHeader(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.Single() : null;

    [Fact(DisplayName = "LOGIN-06 the eleventh attempt in a minute from one address gets 429 unchecked")]
    public async Task LimitAttempts()
    {
        _factory.Settings.Remove("KeyGate:SignInAttemptsPerMinute");
        await _factory.CreateUserAsync(Email);
        var browser = CreateFrom("192.0.2.1");
        var statuses = new List<HttpStatusCode>();
        for (var attempt = 0; attempt < 10; attempt++)
        {
            statuses.Add(await SubmitAsync(browser, "/account/login", "a wrong password"));
        }

        var eleventh = await SubmitAsync(browser, "/Account/Login/", KeyGateFactory.Password);
        var form = await browser.GetAsync("/account/login");
        var elsewhere = await SubmitAsync(CreateFrom("192.0.2.2"), "/account/login", "a wrong password");

        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(HttpStatusCode.TooManyRequests, eleventh);
        Assert.Equal(HttpStatusCode.OK, form.StatusCode);
        Assert.Equal(HttpStatusCode.OK, elsewhere);
    }

    [Fact(DisplayName = "OPS-08 the configured sign-in rate limit is applied")]
    public async Task ApplyConfiguredLimit()
    {
        _factory.Settings["KeyGate:SignInAttemptsPerMinute"] = "2";
        var browser = CreateFrom("192.0.2.1");

        var statuses = new[]
        {
            await SubmitAsync(browser, "/account/login", "x"),
            await SubmitAsync(browser, "/account/login", "x"),
            await SubmitAsync(browser, "/account/login", "x")
        };

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
    }

    [Fact(DisplayName = "OPS-07 a listed proxy's forwarded address and scheme are used")]
    public async Task TrustListedProxy()
    {
        _factory.Settings["KeyGate:TrustedProxies:0"] = Proxy;
        _factory.Settings["KeyGate:SignInAttemptsPerMinute"] = "1";

        var first = await SubmitAsync(CreateFrom(Proxy, Forwarded), "/account/login", "x");
        var sameClient = await SubmitAsync(CreateFrom(Proxy, Forwarded), "/account/login", "x");
        var otherClient = await SubmitAsync(CreateFrom(Proxy, "198.51.100.21"), "/account/login", "x");

        Assert.Equal(
            (HttpStatusCode.OK, HttpStatusCode.TooManyRequests, HttpStatusCode.OK),
            (first, sameClient, otherClient));
        Assert.Equal(HttpStatusCode.OK, await ReadOverHttpAsync());
    }

    [Theory(DisplayName = "OPS-07 forwarded headers from anyone else are ignored")]
    [InlineData(null)]
    [InlineData("192.0.2.99")]
    public async Task IgnoreOtherSources(string? listedProxy)
    {
        _factory.Settings["KeyGate:TrustedProxies:0"] = listedProxy;
        _factory.Settings["KeyGate:SignInAttemptsPerMinute"] = "1";

        var first = await SubmitAsync(CreateFrom(Proxy, Forwarded), "/account/login", "x");
        var rotated = await SubmitAsync(CreateFrom(Proxy, "198.51.100.21"), "/account/login", "x");

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.TooManyRequests), (first, rotated));
        Assert.NotEqual(HttpStatusCode.OK, await ReadOverHttpAsync());
    }

    [Fact(DisplayName = "OPS-09 CORS answers only the origins of active clients' redirect URIs")]
    public async Task RestrictOrigins()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var sales = await admin.AddApplicationAsync("sales");
        var created = await admin.PostForAsync<CreatedClientResponse>(
            $"/api/admin/applications/{sales.Id}/clients",
            ClientDefinitions.Spa("spa") with { RedirectUris = ["https://shop.example:8443/callback"] });

        var registered = await ReadAllowedOriginAsync("https://shop.example:8443");
        var otherPort = await ReadAllowedOriginAsync("https://shop.example");
        var otherScheme = await ReadAllowedOriginAsync("http://shop.example:8443");
        var unknown = await ReadAllowedOriginAsync("https://attacker.example");
        await admin.PostAsync($"/api/admin/clients/{created.Client.Id}/deactivate", null);
        var deactivated = await ReadAllowedOriginAsync("https://shop.example:8443");

        Assert.Equal("https://shop.example:8443", registered);
        Assert.All([otherPort, otherScheme, unknown, deactivated], Assert.Null);
    }

    [Theory(DisplayName = "LOGIN-01 the pages that take credentials cannot be framed")]
    [InlineData("/account/login")]
    [InlineData("/account/signed-out")]
    public async Task RefuseFraming(string url)
    {
        var response = await _factory.CreateBrowser().GetAsync(url);

        Assert.Equal("DENY", ReadHeader(response, "X-Frame-Options"));
        Assert.Equal("frame-ancestors 'none'", ReadHeader(response, "Content-Security-Policy"));
    }
}
