using System.Net;

namespace KeyGate.Tests.Integration;

public sealed class AuthorizationCodeTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();

    public async ValueTask InitializeAsync()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateClientAsync(sales, "web");
        await _factory.CreateClientAsync(sales, "mobile");
        await _factory.CreateUserAsync("ana@example.com");
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [Fact(DisplayName = "OIDC-01 a code with PKCE S256 yields access, ID and refresh tokens")]
    public async Task IssueTokens()
    {
        var tokens = await OAuthDriver.SignInForTokensAsync(_factory.CreateBrowser(), "web", "ana@example.com");

        Assert.Equal(HttpStatusCode.OK, tokens.Status);
        Assert.NotEmpty(tokens.AccessToken);
        Assert.Equal("ana@example.com", TokenResponse.ReadClaims(tokens.IdToken!).GetProperty("email").GetString());
        Assert.NotNull(tokens.RefreshToken);
    }

    [Fact(DisplayName = "OIDC-01 no refresh token is issued without offline_access")]
    public async Task OmitRefreshToken()
    {
        var tokens = await OAuthDriver.SignInForTokensAsync(
            _factory.CreateBrowser(), "web", "ana@example.com", "openid");

        Assert.Equal(HttpStatusCode.OK, tokens.Status);
        Assert.Null(tokens.RefreshToken);
    }

    [Theory(DisplayName = "OIDC-02 an authorization request without PKCE S256 gets an OAuth error and no code")]
    [InlineData("")]
    [InlineData("&code_challenge=abcdefghijklmnopqrstuvwxyz0123456789ABCDEFG&code_challenge_method=plain")]
    public async Task RefuseWeakChallenge(string challenge)
    {
        var url = "/connect/authorize?response_type=code&client_id=web&scope=openid"
            + $"&redirect_uri={Uri.EscapeDataString(KeyGateFactory.RedirectUri)}{challenge}";

        var response = await _factory.CreateBrowser().GetAsync(url);
        var answer = response.Headers.Location?.Query ?? await response.Content.ReadAsStringAsync();

        Assert.Contains("invalid_request", answer, StringComparison.Ordinal);
        Assert.DoesNotContain("code=", answer, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "OIDC-02 a wrong code_verifier is refused without a token")]
    public async Task RefuseWrongVerifier()
    {
        var browser = _factory.CreateBrowser();
        var url = OAuthDriver.BuildAuthorizeUrl("web", Pkce.Create(), "openid");
        var code = await OAuthDriver.AuthorizeAsync(browser, url, "ana@example.com");

        var tokens = await OAuthDriver.ExchangeCodeAsync(browser, "web", code, Pkce.Create().Verifier);

        Assert.Equal("invalid_grant", tokens.Error);
        Assert.False(tokens.Body.TryGetProperty("access_token", out _));
    }

    [Fact(DisplayName = "LOGIN-01 an authorization request without a session shows the Portuguese sign-in page")]
    public async Task ShowSignInPage()
    {
        var browser = _factory.CreateBrowser();

        var response = await browser.GetAsync(OAuthDriver.BuildAuthorizeUrl("web", Pkce.Create(), "openid"));
        var page = await browser.GetStringAsync(response.Headers.Location);

        Assert.Equal("/account/login", response.Headers.Location!.AbsolutePath);
        Assert.Contains("lang=\"pt-BR\"", page, StringComparison.Ordinal);
        Assert.Contains("type=\"email\"", page, StringComparison.Ordinal);
        Assert.Contains("type=\"password\"", page, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "LOGIN-02 one sign-in serves a second client without consent or password")]
    public async Task ReuseSession()
    {
        var browser = _factory.CreateBrowser();
        await OAuthDriver.SignInForTokensAsync(browser, "web", "ana@example.com");

        var response = await browser.GetAsync(OAuthDriver.BuildAuthorizeUrl("mobile", Pkce.Create(), "openid"));

        Assert.Equal("app.example", response.Headers.Location!.Host);
        Assert.NotNull(OAuthDriver.ReadQuery(response.Headers.Location, "code"));
    }
}
