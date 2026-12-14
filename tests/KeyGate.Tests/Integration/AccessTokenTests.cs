using System.Net;
using System.Net.Http.Headers;

namespace KeyGate.Tests.Integration;

public sealed class AccessTokenTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();

    public async ValueTask InitializeAsync()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        var billing = await _factory.CreateApplicationAsync("billing");
        await _factory.CreateClientAsync(sales, "web");
        var user = await _factory.CreateUserAsync("ana@example.com");
        await _factory.AssignRoleAsync(sales, user, "manager");
        await _factory.AssignRoleAsync(billing, user, "auditor");
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<TokenResponse> SignInAsync() =>
        OAuthDriver.SignInForTokensAsync(_factory.CreateBrowser(), "web", "ana@example.com");

    private static async Task<HttpStatusCode> CallAsync(
        Microsoft.AspNetCore.Builder.WebApplication api, string path, string token)
    {
        using var client = Microsoft.AspNetCore.TestHost.HostBuilderTestServerExtensions.GetTestClient(api);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (await client.GetAsync(path)).StatusCode;
    }

    [Fact(DisplayName = "OIDC-03 an unregistered redirect_uri gets an error page and no redirect")]
    public async Task RefuseUnknownRedirect()
    {
        var url = OAuthDriver.BuildAuthorizeUrl("web", Pkce.Create(), "openid", "https://evil.example/callback");

        var response = await _factory.CreateBrowser().GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact(DisplayName = "OIDC-04 a .NET API validates the signed access token with discovery and JWKS only")]
    public async Task ValidateInResourceApi()
    {
        var tokens = await SignInAsync();
        await using var api = await ResourceApi.StartAsync(_factory, "sales");

        Assert.Equal(3, tokens.AccessToken.Split('.').Length);
        Assert.Equal(HttpStatusCode.OK, await CallAsync(api, "/", tokens.AccessToken));
        Assert.Equal(HttpStatusCode.OK, await CallAsync(api, "/managers", tokens.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, await CallAsync(api, "/", tokens.AccessToken[..^4] + "AAAA"));
    }

    [Fact(DisplayName = "OIDC-05 the audience is the client's application and only its roles are present")]
    public async Task ScopeRolesToApplication()
    {
        var claims = TokenResponse.ReadClaims((await SignInAsync()).AccessToken);

        Assert.Equal("sales", claims.GetProperty("aud").GetString());
        Assert.Equal("manager", claims.GetProperty("role").GetString());
        Assert.False(claims.TryGetProperty("keygate_stamp", out _));
    }

    [Fact(DisplayName = "OIDC-06 access tokens live for ten minutes")]
    public async Task LimitLifetime()
    {
        var claims = TokenResponse.ReadClaims((await SignInAsync()).AccessToken);

        Assert.Equal(600, claims.GetProperty("exp").GetInt64() - claims.GetProperty("iat").GetInt64());
    }
}
