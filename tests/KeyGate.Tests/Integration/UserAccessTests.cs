using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

public sealed class UserAccessTests : IAsyncLifetime
{
    private const string Email = "ana@example.com";
    private const string NewTemporary = "another temporary password";

    private readonly KeyGateFactory _factory = new();
    private HttpClient _admin = null!;
    private Guid _user;

    public async ValueTask InitializeAsync()
    {
        _admin = await _factory.CreateAdminClientAsync();
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateClientAsync(sales, "spa");
        _user = (await _factory.CreateUserAsync(Email)).Id;
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private async Task<HttpStatusCode> PostAsync(string action, object? body = null) =>
        (await _admin.PostAsJsonAsync($"/api/admin/users/{_user}/{action}", body ?? new { })).StatusCode;

    private Task<TokenResponse> RefreshAsync(string refreshToken) =>
        OAuthDriver.RefreshAsync(_factory.CreateBrowser(), "spa", refreshToken);

    /// <summary>The path the browser is sent to after submitting the sign-in form, or null when refused.</summary>
    private async Task<string?> SubmitSignInAsync(string password = KeyGateFactory.Password)
    {
        var response = await OAuthDriver.SignInAsync(_factory.CreateBrowser(), "/account/login", Email, password);
        return response.Headers.Location?.OriginalString;
    }

    private async Task<bool> HasSessionAsync(HttpClient browser)
    {
        var response = await browser.GetAsync(
            OAuthDriver.BuildAuthorizeUrl("spa", Pkce.Create(), "openid"));
        return response.Headers.Location?.ToString().Contains("code=") == true;
    }

    [Fact(DisplayName = "USER-04 deactivation revokes and refuses sign-in, and reactivation allows it again")]
    public async Task DeactivateAndActivate()
    {
        var browser = _factory.CreateBrowser();
        var tokens = await OAuthDriver.SignInForTokensAsync(browser, "spa", Email);

        Assert.Equal(HttpStatusCode.NoContent, await PostAsync("deactivate"));
        var refresh = await RefreshAsync(tokens.RefreshToken!);
        var session = await HasSessionAsync(browser);
        var refused = await SubmitSignInAsync();
        var record = await _admin.GetFromJsonAsync<UserDetailResponse>($"/api/admin/users/{_user}");
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync("activate"));
        var allowed = await SubmitSignInAsync();

        Assert.Equal("invalid_grant", refresh.Error);
        Assert.False(session);
        Assert.Null(refused);
        Assert.True(record!.IsDisabled);
        Assert.NotNull(allowed);
        Assert.Equal("invalid_grant", (await RefreshAsync(tokens.RefreshToken!)).Error);
    }

    [Fact(DisplayName = "USER-06 a password reset revokes, ends the session, unlocks and marks it temporary")]
    public async Task ResetPassword()
    {
        var browser = _factory.CreateBrowser();
        var tokens = await OAuthDriver.SignInForTokensAsync(browser, "spa", Email);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await SubmitSignInAsync("a wrong password");
        }

        var locked = await SubmitSignInAsync();
        var status = await PostAsync("reset-password", new ResetPasswordRequest(NewTemporary));
        var refresh = await RefreshAsync(tokens.RefreshToken!);
        var session = await HasSessionAsync(browser);
        var oldPassword = await SubmitSignInAsync();
        var newPassword = await SubmitSignInAsync(NewTemporary);

        Assert.Null(locked);
        Assert.Equal(HttpStatusCode.NoContent, status);
        Assert.Equal("invalid_grant", refresh.Error);
        Assert.False(session);
        Assert.Null(oldPassword);
        Assert.StartsWith("/account/change-password", newPassword);
    }

    [Fact(DisplayName = "USER-06 a reset with a short password answers 400 and changes nothing")]
    public async Task RefuseShortPassword()
    {
        var status = await PostAsync("reset-password", new ResetPasswordRequest("short"));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.NotNull(await SubmitSignInAsync());
    }
}
