using System.Net;
using KeyGate.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

public sealed class PasswordAndSessionTests : IAsyncLifetime
{
    private const string NewPassword = "a brand new passphrase";
    private readonly KeyGateFactory _factory = new();
    private HttpClient _browser = null!;

    public async ValueTask InitializeAsync()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateClientAsync(sales, "web");
        await _factory.CreateUserAsync("ana@example.com");
        await _factory.CreateUserAsync("new@example.com", mustChangePassword: true);
        _browser = _factory.CreateBrowser();
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private static string AuthorizeUrl() => OAuthDriver.BuildAuthorizeUrl("web", Pkce.Create(), "openid");

    /// <summary>Signs in with the temporary password and returns the change screen's address.</summary>
    private async Task<string> StartChangeAsync()
    {
        var challenge = await _browser.GetAsync(AuthorizeUrl());
        var signedIn = await OAuthDriver.SignInAsync(_browser, challenge.Headers.Location!.PathAndQuery, "new@example.com");
        return signedIn.Headers.Location!.OriginalString;
    }

    private Task<HttpResponseMessage> ChangeAsync(string url, string password, string? confirmation = null) =>
        OAuthDriver.SubmitFormAsync(
            _browser, url, new() { ["NewPassword"] = password, ["Confirmation"] = confirmation ?? password });

    private Task<bool> CheckPasswordAsync(string password) => _factory.ExecuteScopeAsync(async provider =>
    {
        var users = provider.GetRequiredService<UserManager<KeyGateUser>>();
        return await users.CheckPasswordAsync((await users.FindByEmailAsync("new@example.com"))!, password);
    });

    [Fact(DisplayName = "LOGIN-07 a temporary password must be replaced before any authorization completes")]
    public async Task RequirePasswordChange()
    {
        var changeUrl = await StartChangeAsync();

        var beforeChange = await _browser.GetAsync(AuthorizeUrl());
        var changed = await ChangeAsync(changeUrl, NewPassword);
        var afterChange = await _browser.GetAsync(changed.Headers.Location);

        Assert.StartsWith("/account/change-password", changeUrl, StringComparison.Ordinal);
        Assert.Equal("/account/login", beforeChange.Headers.Location!.AbsolutePath);
        Assert.NotNull(OAuthDriver.ReadQuery(afterChange.Headers.Location!, "code"));
        Assert.True(await CheckPasswordAsync(NewPassword));
    }

    [Theory(DisplayName = "LOGIN-08 a new password that is short, unchanged or unconfirmed is refused with the reason")]
    [InlineData("short", "short", "pelo menos 12 caracteres")]
    [InlineData(KeyGateFactory.Password, KeyGateFactory.Password, "diferente da provisória")]
    [InlineData(NewPassword, "something else entirely", "não confere")]
    public async Task RefuseNewPassword(string password, string confirmation, string reason)
    {
        var changeUrl = await StartChangeAsync();

        var response = await ChangeAsync(changeUrl, password, confirmation);
        var page = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(reason, page, StringComparison.Ordinal);
        Assert.True(await CheckPasswordAsync(KeyGateFactory.Password));
    }

    [Fact(DisplayName = "LOGIN-09 a form without an antiforgery token is refused with 400")]
    public async Task RefuseForgedForm()
    {
        var response = await _browser.PostAsync("/account/login", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["Email"] = "ana@example.com", ["Password"] = KeyGateFactory.Password }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory(DisplayName = "LOGIN-09 an external return address is ignored")]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    public async Task IgnoreExternalReturn(string returnUrl)
    {
        var url = $"/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}";

        var response = await OAuthDriver.SignInAsync(_browser, url, "ana@example.com");

        Assert.Equal("/", response.Headers.Location!.OriginalString);
    }

    [Fact(DisplayName = "LOGIN-13 a session unused for more than 8 hours asks for a new sign-in")]
    public async Task ExpireIdleSession()
    {
        await OAuthDriver.SignInForTokensAsync(_browser, "web", "ana@example.com");

        _factory.Time.Advance(TimeSpan.FromHours(7));
        var stillActive = await _browser.GetAsync(AuthorizeUrl());
        _factory.Time.Advance(TimeSpan.FromHours(7));
        var renewed = await _browser.GetAsync(AuthorizeUrl());
        _factory.Time.Advance(TimeSpan.FromHours(8) + TimeSpan.FromMinutes(1));
        var idle = await _browser.GetAsync(AuthorizeUrl());

        Assert.Equal("app.example", stillActive.Headers.Location!.Host);
        Assert.Equal("app.example", renewed.Headers.Location!.Host);
        Assert.Equal("/account/login", idle.Headers.Location!.AbsolutePath);
    }
}
