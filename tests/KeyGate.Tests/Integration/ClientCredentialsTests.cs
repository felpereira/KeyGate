namespace KeyGate.Tests.Integration;

public sealed class ClientCredentialsTests : IAsyncLifetime
{
    private const string Secret = "a-secret-only-for-tests";
    private readonly KeyGateFactory _factory = new();
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateApplicationAsync("billing");
        await _factory.CreateApplicationAsync("payroll");
        await _factory.CreateClientAsync(sales, "worker", Secret, "billing");
        await _factory.CreateClientAsync(sales, "web");
        _client = _factory.CreateBrowser();
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<TokenResponse> RequestAsync(string clientId, string? secret, string? scope)
    {
        var fields = new Dictionary<string, string> { ["grant_type"] = "client_credentials", ["client_id"] = clientId };
        if (secret is not null)
        {
            fields["client_secret"] = secret;
        }

        if (scope is not null)
        {
            fields["scope"] = scope;
        }

        return OAuthDriver.RequestTokenAsync(_client, fields);
    }

    [Theory(DisplayName = "OIDC-14 a granted scope yields a service token without roles or refresh token")]
    [InlineData("billing", "billing")]
    [InlineData(null, "sales")]
    public async Task IssueServiceToken(string? scope, string audience)
    {
        var tokens = await RequestAsync("worker", Secret, scope);

        var claims = TokenResponse.ReadClaims(tokens.AccessToken);
        Assert.Equal(audience, claims.GetProperty("aud").GetString());
        Assert.Equal("worker", claims.GetProperty("sub").GetString());
        Assert.False(claims.TryGetProperty("role", out _));
        Assert.Null(tokens.RefreshToken);
    }

    [Theory(DisplayName = "OIDC-15 a wrong secret, a public client or an ungranted scope is refused")]
    [InlineData("worker", "wrong-secret", "billing")]
    [InlineData("web", null, "sales")]
    [InlineData("worker", Secret, "payroll")]
    public async Task RefuseServiceToken(string clientId, string? secret, string scope)
    {
        var tokens = await RequestAsync(clientId, secret, scope);

        Assert.NotNull(tokens.Error);
        Assert.False(tokens.Body.TryGetProperty("access_token", out _));
    }

    [Fact(DisplayName = "OIDC-16 the password grant is refused")]
    public async Task RefusePasswordGrant()
    {
        var tokens = await OAuthDriver.RequestTokenAsync(_client, new()
        {
            ["grant_type"] = "password",
            ["client_id"] = "web",
            ["username"] = "ana@example.com",
            ["password"] = KeyGateFactory.Password
        });

        Assert.Equal("unsupported_grant_type", tokens.Error);
    }

    [Fact(DisplayName = "OIDC-16 the implicit grant is refused")]
    public async Task RefuseImplicitGrant()
    {
        var url = "/connect/authorize?response_type=token&client_id=web&scope=openid"
            + $"&redirect_uri={Uri.EscapeDataString(KeyGateFactory.RedirectUri)}";

        var response = await _client.GetAsync(url);
        var answer = response.Headers.Location?.OriginalString ?? await response.Content.ReadAsStringAsync();

        Assert.Contains("unsupported_response_type", answer, StringComparison.Ordinal);
        Assert.DoesNotContain("access_token", answer, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "OIDC-17 prompt=none without a session returns login_required to the client")]
    public async Task RequireLogin()
    {
        var url = OAuthDriver.BuildAuthorizeUrl("web", Pkce.Create(), "openid", extra: "&prompt=none");

        var response = await _client.GetAsync(url);

        Assert.Equal("app.example", response.Headers.Location!.Host);
        Assert.Equal("login_required", OAuthDriver.ReadQuery(response.Headers.Location, "error"));
    }
}
