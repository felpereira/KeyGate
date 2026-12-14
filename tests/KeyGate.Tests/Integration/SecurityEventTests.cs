using System.Net.Http.Json;
using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

public sealed class SecurityEventTests : IAsyncLifetime
{
    private const string Email = "ana@example.com";
    private const string Typed = "typed-into-the-wrong-field";

    private readonly KeyGateFactory _factory = new();
    private HttpClient _admin = null!;
    private string _user = null!;

    public async ValueTask InitializeAsync()
    {
        _admin = await _factory.CreateAdminClientAsync();
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateClientAsync(sales, "spa");
        _user = (await _factory.CreateUserAsync(Email)).Id.ToString();
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task SubmitSignInAsync(string email, string password) =>
        OAuthDriver.SignInAsync(_factory.CreateBrowser(), "/account/login", email, password);

    private async Task<List<(string Action, string? Target)>> ListEventsAsync() =>
        [.. (await _admin.GetFromJsonAsync<PagedResult<AuditEntryResponse>>("/api/admin/audit-entries?pageSize=100"))!
            .Items.Select(entry => (entry.Action, entry.TargetId))];

    [Fact(DisplayName = "AUD-02 failed sign-ins and the lockout they cause are recorded without what was typed")]
    public async Task RecordFailuresAndLockout()
    {
        await SubmitSignInAsync(Typed + "@example.com", "whatever it is");
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await SubmitSignInAsync(Email, "a wrong password");
        }

        var events = await ListEventsAsync();
        var body = await _admin.GetStringAsync("/api/admin/audit-entries?pageSize=100");

        Assert.Equal(5, events.Count(item => item == ("sign_in.failed", _user)));
        Assert.Single(events, item => item == ("sign_in.failed", (string?)null));
        Assert.Single(events, item => item == ("sign_in.locked_out", _user));
        Assert.DoesNotContain(Typed, body, StringComparison.Ordinal);
        Assert.DoesNotContain("a wrong password", body, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "AUD-02 the change of a temporary password is recorded")]
    public async Task RecordPasswordChange()
    {
        var user = await _factory.CreateUserAsync("temp@example.com", mustChangePassword: true);
        var browser = _factory.CreateBrowser();
        var signedIn = await OAuthDriver.SignInAsync(browser, "/account/login", "temp@example.com");

        await OAuthDriver.SubmitFormAsync(browser, signedIn.Headers.Location!.OriginalString, new()
        {
            ["NewPassword"] = "a brand new passphrase",
            ["Confirmation"] = "a brand new passphrase"
        });

        Assert.Contains(("password.changed", user.Id.ToString()), await ListEventsAsync());
    }

    [Fact(DisplayName = "AUD-02 a reused refresh token is recorded, a retry within the tolerance is not")]
    public async Task RecordRefreshTokenReuse()
    {
        var tokens = await OAuthDriver.SignInForTokensAsync(_factory.CreateBrowser(), "spa", Email);
        await OAuthDriver.RefreshAsync(_factory.CreateBrowser(), "spa", tokens.RefreshToken!);
        await OAuthDriver.RefreshAsync(_factory.CreateBrowser(), "spa", tokens.RefreshToken!);
        var afterRetry = await ListEventsAsync();

        _factory.Time.Advance(TimeSpan.FromMinutes(1));
        var reused = await OAuthDriver.RefreshAsync(_factory.CreateBrowser(), "spa", tokens.RefreshToken!);
        var afterReuse = await ListEventsAsync();

        Assert.DoesNotContain(afterRetry, item => item.Action == "token.reuse_detected");
        Assert.Equal("invalid_grant", reused.Error);
        Assert.Single(afterReuse, item => item == ("token.reuse_detected", _user));
    }

    [Fact(DisplayName = "AUD-02 a reused authorization code is recorded")]
    public async Task RecordCodeReuse()
    {
        var pkce = Pkce.Create();
        var browser = _factory.CreateBrowser();
        var code = await OAuthDriver.AuthorizeAsync(
            browser, OAuthDriver.BuildAuthorizeUrl("spa", pkce, OAuthDriver.AllScopes), Email);
        await OAuthDriver.ExchangeCodeAsync(browser, "spa", code, pkce.Verifier);

        var again = await OAuthDriver.ExchangeCodeAsync(browser, "spa", code, pkce.Verifier);

        Assert.Equal("invalid_grant", again.Error);
        Assert.Contains(("token.reuse_detected", _user), await ListEventsAsync());
    }
}
