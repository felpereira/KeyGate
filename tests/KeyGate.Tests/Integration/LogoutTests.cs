using System.Net;

namespace KeyGate.Tests.Integration;

public sealed class LogoutTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();
    private HttpClient _browser = null!;

    public async ValueTask InitializeAsync()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateClientAsync(sales, "web");
        await _factory.CreateClientAsync(sales, "mobile");
        await _factory.CreateUserAsync("ana@example.com");
        await _factory.CreateUserAsync("bob@example.com");
        _browser = _factory.CreateBrowser();
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<TokenResponse> SignInAsync(string clientId = "web") =>
        OAuthDriver.SignInForTokensAsync(_browser, clientId, "ana@example.com");

    private async Task<bool> CanRefreshAsync(string clientId, TokenResponse tokens) =>
        (await OAuthDriver.RefreshAsync(_browser, clientId, tokens.RefreshToken!)).Error is null;

    private async Task<bool> HasSessionAsync()
    {
        var response = await _browser.GetAsync(OAuthDriver.BuildAuthorizeUrl("web", Pkce.Create(), "openid"));
        return response.Headers.Location!.Host == "app.example";
    }

    private Task<HttpResponseMessage> ConfirmAsync(Uri confirmation) => Confirm(_browser, confirmation);

    private static async Task<HttpResponseMessage> Confirm(HttpClient browser, Uri confirmation)
    {
        var page = await browser.GetStringAsync(confirmation);
        var fields = OAuthDriver.ReadHiddenFields(page);
        fields["confirm"] = "true";
        return await browser.PostAsync("/connect/logout", new FormUrlEncodedContent(fields));
    }

    [Fact(DisplayName = "LOGIN-10 logout with the user's ID token ends the session and revokes that client only")]
    public async Task EndSessionWithHint()
    {
        var web = await SignInAsync();
        var mobile = await SignInAsync("mobile");

        var response = await _browser.GetAsync($"/connect/logout?id_token_hint={web.IdToken}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.False(await HasSessionAsync());
        Assert.False(await CanRefreshAsync("web", web));
        Assert.True(await CanRefreshAsync("mobile", mobile));
    }

    [Fact(DisplayName = "LOGIN-12 logout without a hint asks before ending the session")]
    public async Task ConfirmWithoutHint()
    {
        var tokens = await SignInAsync();

        var response = await _browser.GetAsync("/connect/logout?client_id=web");
        var keptSession = await HasSessionAsync();
        await ConfirmAsync(new Uri(_browser.BaseAddress!, response.Headers.Location!));

        Assert.StartsWith("/account/logout", response.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.True(keptSession);
        Assert.False(await HasSessionAsync());
        Assert.False(await CanRefreshAsync("web", tokens));
    }

    [Fact(DisplayName = "LOGIN-12 another user's ID token asks first and revokes only the signed-in user")]
    public async Task ConfirmForeignHint()
    {
        var other = _factory.CreateBrowser();
        var bob = await OAuthDriver.SignInForTokensAsync(other, "web", "bob@example.com");
        var ana = await SignInAsync();

        var response = await _browser.GetAsync($"/connect/logout?id_token_hint={bob.IdToken}");
        var keptSession = await HasSessionAsync();
        await ConfirmAsync(new Uri(_browser.BaseAddress!, response.Headers.Location!));

        Assert.StartsWith("/account/logout", response.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.True(keptSession);
        Assert.False(await CanRefreshAsync("web", ana));
        Assert.True(await CanRefreshAsync("web", bob));
    }

    [Fact(DisplayName = "LOGIN-12 an invalid ID token hint asks before ending the session")]
    public async Task ConfirmInvalidHint()
    {
        await SignInAsync();

        var response = await _browser.GetAsync("/connect/logout?id_token_hint=not-a-token&client_id=web");

        Assert.StartsWith("/account/logout", response.Headers.Location?.OriginalString, StringComparison.Ordinal);
        Assert.True(await HasSessionAsync());
    }

    [Fact(DisplayName = "LOGIN-12 a confirmation without the antiforgery token ends nothing")]
    public async Task RefuseForgedConfirmation()
    {
        await SignInAsync();

        var response = await _browser.PostAsync("/connect/logout", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["confirm"] = "true" }));

        Assert.True(await HasSessionAsync());
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "LOGIN-09 a logout confirmation with a forged antiforgery token answers 400")]
    public async Task RefuseForgedToken()
    {
        await SignInAsync();

        var response = await _browser.PostAsync("/connect/logout", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["confirm"] = "true", ["__RequestVerificationToken"] = "forged" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(await HasSessionAsync());
    }

    [Fact(DisplayName = "LOGIN-12 a POST from another site, which carries no cookie, asks before ending")]
    public async Task KeepSessionOnCrossSitePost()
    {
        await SignInAsync();

        // A browser withholds the SameSite=Lax cookie here: a client with no cookies stands for that.
        var response = await _factory.CreateBrowser().PostAsync(
            "/connect/logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["client_id"] = "web" }));
        var followed = await _browser.GetAsync(response.Headers.Location);

        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal("/connect/logout?client_id=web", response.Headers.Location!.OriginalString);
        Assert.StartsWith("/account/logout", followed.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.True(await HasSessionAsync());
    }

    [Fact(DisplayName = "LOGIN-14 logout without a session revokes the hinted user's tokens without asking")]
    public async Task RevokeWithoutSession()
    {
        var tokens = await SignInAsync();

        var response = await _factory.CreateBrowser().GetAsync($"/connect/logout?id_token_hint={tokens.IdToken}");

        Assert.Equal("/account/signed-out", response.Headers.Location!.OriginalString);
        Assert.False(await CanRefreshAsync("web", tokens));
    }
}
