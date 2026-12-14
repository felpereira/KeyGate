namespace KeyGate.Tests.Integration;

public sealed class RefreshTokenTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();
    private HttpClient _browser = null!;

    public async ValueTask InitializeAsync()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateClientAsync(sales, "web");
        await _factory.CreateUserAsync("ana@example.com");
        _browser = _factory.CreateBrowser();
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<TokenResponse> SignInAsync() => OAuthDriver.SignInForTokensAsync(_browser, "web", "ana@example.com");

    private Task<TokenResponse> RefreshAsync(TokenResponse previous) =>
        OAuthDriver.RefreshAsync(_browser, "web", previous.RefreshToken!);

    [Fact(DisplayName = "OIDC-07 a refresh issues new tokens whose refresh lasts 14 days from that moment")]
    public async Task RotateRefreshToken()
    {
        var first = await SignInAsync();
        _factory.Time.Advance(TimeSpan.FromDays(1));

        var second = await RefreshAsync(first);

        Assert.Null(second.Error);
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.NotEmpty(second.AccessToken);
        var expiration = await _factory.ReadNewestRefreshExpirationAsync();
        var expected = _factory.Time.GetUtcNow().UtcDateTime.AddDays(14);
        Assert.InRange(expiration, expected.AddMinutes(-1), expected.AddMinutes(1));
    }

    [Fact(DisplayName = "OIDC-08 a used refresh token is accepted again within 30 seconds")]
    public async Task AcceptRetry()
    {
        var first = await SignInAsync();
        await RefreshAsync(first);
        _factory.Time.Advance(TimeSpan.FromSeconds(20));

        var retry = await RefreshAsync(first);

        Assert.Null(retry.Error);
        Assert.NotNull(retry.RefreshToken);
    }

    [Fact(DisplayName = "OIDC-09 reuse after 30 seconds is refused and revokes the whole authorization")]
    public async Task RevokeOnReuse()
    {
        var first = await SignInAsync();
        var second = await RefreshAsync(first);
        _factory.Time.Advance(TimeSpan.FromSeconds(31));

        var reuse = await RefreshAsync(first);
        var descendant = await RefreshAsync(second);

        Assert.Equal("invalid_grant", reuse.Error);
        Assert.Equal("invalid_grant", descendant.Error);
    }

    [Fact(DisplayName = "OIDC-10 a code exchanged twice is refused and its tokens are revoked")]
    public async Task RevokeOnCodeReuse()
    {
        var pkce = Pkce.Create();
        var url = OAuthDriver.BuildAuthorizeUrl("web", pkce, OAuthDriver.AllScopes);
        var code = await OAuthDriver.AuthorizeAsync(_browser, url, "ana@example.com");
        var first = await OAuthDriver.ExchangeCodeAsync(_browser, "web", code, pkce.Verifier);

        var second = await OAuthDriver.ExchangeCodeAsync(_browser, "web", code, pkce.Verifier);

        Assert.Equal("invalid_grant", second.Error);
        Assert.Equal("invalid_grant", (await RefreshAsync(first)).Error);
    }
}
