using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

public sealed class LoggingTests : IAsyncLifetime
{
    private const string Email = "ana@example.com";
    private const string WrongPassword = "a mistaken password";
    private const string NewPassword = "a brand new passphrase";
    private const string ResetPassword = "another temporary password";

    private readonly KeyGateFactory _factory = new();

    public ValueTask InitializeAsync()
    {
        // The most talkative configuration an operator could set.
        _factory.Settings["Logging:LogLevel:Default"] = "Trace";
        _factory.Settings["Logging:LogLevel:Microsoft.AspNetCore"] = "Trace";
        _factory.Settings["Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics"] = "Trace";
        _factory.Settings["Logging:LogLevel:OpenIddict.Server"] = "Trace";
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [Fact(DisplayName = "OPS-01 no password, token, code, secret or cookie reaches the log")]
    public async Task KeepSecretsOutOfLogs()
    {
        var secrets = new List<string>
        {
            KeyGateFactory.Password, WrongPassword, NewPassword, ResetPassword, AdminApi.TemporaryPassword
        };
        var admin = await _factory.CreateAdminClientAsync();
        secrets.Add(admin.DefaultRequestHeaders.Authorization!.Parameter!);
        var sales = await admin.AddApplicationAsync("sales");
        var clients = $"/api/admin/applications/{sales.Id}/clients";
        await admin.PostForAsync<CreatedClientResponse>(clients, ClientDefinitions.Spa("spa"));
        var service = await admin.PostForAsync<CreatedClientResponse>(clients, ClientDefinitions.Service("worker"));
        secrets.Add(service.ClientSecret!);
        var user = await admin.AddUserAsync(Email);

        var browser = _factory.CreateBrowser();
        await OAuthDriver.SignInAsync(browser, "/account/login", Email, WrongPassword);
        var signedIn = await OAuthDriver.SignInAsync(browser, "/account/login", Email, AdminApi.TemporaryPassword);
        var changed = await OAuthDriver.SubmitFormAsync(browser, signedIn.Headers.Location!.OriginalString, new()
        {
            ["NewPassword"] = NewPassword,
            ["Confirmation"] = NewPassword
        });
        secrets.AddRange(ReadCookies(changed));

        var pkce = Pkce.Create();
        var code = await OAuthDriver.AuthorizeAsync(
            browser, OAuthDriver.BuildAuthorizeUrl("spa", pkce, OAuthDriver.AllScopes), Email);
        var tokens = await OAuthDriver.ExchangeCodeAsync(browser, "spa", code, pkce.Verifier);
        var refreshed = await OAuthDriver.RefreshAsync(browser, "spa", tokens.RefreshToken!);
        var serviceToken = await OAuthDriver.RequestTokenAsync(_factory.CreateBrowser(), new()
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = "worker",
            ["client_secret"] = service.ClientSecret!
        });
        // The two places where an ID token travels inside a redirect of KeyGate's own: the return address of
        // the sign-in, and the logout confirmation asked for another user's hint.
        var stranger = _factory.CreateBrowser();
        var hinted = OAuthDriver.BuildAuthorizeUrl(
            "spa", Pkce.Create(), "openid", extra: $"&id_token_hint={refreshed.IdToken}");
        var challenged = await stranger.GetAsync(hinted);
        await OAuthDriver.SignInAsync(stranger, challenged.Headers.Location!.PathAndQuery, Email, NewPassword);
        await _factory.CreateUserAsync("bob@example.com");
        var otherBrowser = _factory.CreateBrowser();
        await OAuthDriver.SignInAsync(otherBrowser, "/account/login", "bob@example.com");
        var asked = await otherBrowser.GetAsync($"/connect/logout?id_token_hint={refreshed.IdToken}");
        Assert.StartsWith("/account/logout", asked.Headers.Location!.OriginalString, StringComparison.Ordinal);
        var logout = await browser.GetAsync($"/connect/logout?id_token_hint={refreshed.IdToken}");
        await admin.PostAsJsonAsync(
            $"/api/admin/users/{user.Id}/reset-password", new ResetPasswordRequest(ResetPassword));
        secrets.AddRange(
        [
            code, pkce.Verifier, tokens.AccessToken, tokens.RefreshToken!, tokens.IdToken!, refreshed.AccessToken, refreshed.IdToken!,
            refreshed.RefreshToken!, serviceToken.AccessToken
        ]);

        Assert.True((int)logout.StatusCode < 400, logout.StatusCode.ToString());
        Assert.NotEmpty(_factory.Logs.Entries);
        var leaked = _factory.Logs.Entries
            .Where(entry => secrets.Any(secret => entry.Contains(secret, StringComparison.Ordinal)))
            .Select(entry => entry[..Math.Min(entry.Length, 200)])
            .ToList();
        Assert.Empty(leaked);
    }

    private static IEnumerable<string> ReadCookies(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.Select(cookie => cookie.Split(';')[0].Split('=', 2)[1]).Where(value => value.Length > 20)
            : [];
}
