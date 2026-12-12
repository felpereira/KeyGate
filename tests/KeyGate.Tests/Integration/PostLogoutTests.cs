using System.Net;

namespace KeyGate.Tests.Integration;

public sealed class PostLogoutTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();
    private HttpClient _browser = null!;
    private string _idToken = null!;

    public async ValueTask InitializeAsync()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateClientAsync(sales, "web");
        await _factory.CreateUserAsync("ana@example.com");
        _browser = _factory.CreateBrowser();
        _idToken = (await OAuthDriver.SignInForTokensAsync(_browser, "web", "ana@example.com")).IdToken!;
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<HttpResponseMessage> LogOutAsync(string? redirectUri) =>
        _browser.GetAsync($"/connect/logout?id_token_hint={_idToken}"
            + (redirectUri is null ? "" : $"&post_logout_redirect_uri={Uri.EscapeDataString(redirectUri)}"));

    [Fact(DisplayName = "LOGIN-11 logout returns to a registered post_logout_redirect_uri")]
    public async Task ReturnToRegisteredUri()
    {
        var response = await LogOutAsync(KeyGateFactory.PostLogoutRedirectUri);

        Assert.Equal(KeyGateFactory.PostLogoutRedirectUri, response.Headers.Location!.OriginalString);
    }

    [Fact(DisplayName = "LOGIN-11 logout without a post_logout_redirect_uri shows the signed-out page")]
    public async Task ShowSignedOutPage()
    {
        var response = await LogOutAsync(null);
        var page = WebUtility.HtmlDecode(await _browser.GetStringAsync(response.Headers.Location));

        Assert.Contains("Você saiu.", page, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "OIDC-18 an unregistered post_logout_redirect_uri is never followed")]
    public async Task RefuseUnknownUri()
    {
        var response = await LogOutAsync("https://evil.example/");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }
}
