using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

public sealed class GrantStateTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();
    private HttpClient _browser = null!;
    private KeyGateUser _user = null!;
    private ApplicationRole _role = null!;

    public async ValueTask InitializeAsync()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateApplicationAsync("billing");
        await _factory.CreateClientAsync(sales, "web");
        await _factory.CreateClientAsync(sales, "server", "a-secret-only-for-tests", "billing");
        _user = await _factory.CreateUserAsync("ana@example.com");
        _role = await _factory.AssignRoleAsync(sales, _user, "manager");
        _browser = _factory.CreateBrowser();
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<TokenResponse> SignInAsync() => OAuthDriver.SignInForTokensAsync(_browser, "web", "ana@example.com");

    private Task<TokenResponse> RefreshAsync(TokenResponse previous) =>
        OAuthDriver.RefreshAsync(_browser, "web", previous.RefreshToken!);

    private Task DisableUserAsync() => _factory.ExecuteScopeAsync(async provider =>
    {
        var users = provider.GetRequiredService<UserManager<KeyGateUser>>();
        var user = (await users.FindByIdAsync(_user.Id.ToString()))!;
        user.IsDisabled = true;
        await users.UpdateAsync(user);
    });

    [Fact(DisplayName = "OIDC-11 the chain of refresh tokens ends 30 days after the sign-in")]
    public async Task EndChainAfterThirtyDays()
    {
        var tokens = await SignInAsync();
        var signedInAt = _factory.Time.GetUtcNow().UtcDateTime;
        foreach (var days in new[] { 13, 13 })
        {
            _factory.Time.Advance(TimeSpan.FromDays(days));
            tokens = await RefreshAsync(tokens);
            Assert.Null(tokens.Error);
        }

        var expiration = await _factory.ReadNewestRefreshExpirationAsync();
        _factory.Time.Advance(TimeSpan.FromDays(5));

        Assert.InRange(expiration, signedInAt.AddDays(30).AddMinutes(-1), signedInAt.AddDays(30).AddMinutes(1));
        Assert.Equal("invalid_grant", (await RefreshAsync(tokens)).Error);
    }

    [Fact(DisplayName = "OIDC-12 a user disabled after the code was issued cannot exchange it")]
    public async Task RefuseExchangeOfDisabledUser()
    {
        var pkce = Pkce.Create();
        var url = OAuthDriver.BuildAuthorizeUrl("web", pkce, "openid");
        var code = await OAuthDriver.AuthorizeAsync(_browser, url, "ana@example.com");
        await DisableUserAsync();

        var tokens = await OAuthDriver.ExchangeCodeAsync(_browser, "web", code, pkce.Verifier);

        Assert.Equal("invalid_grant", tokens.Error);
    }

    [Fact(DisplayName = "OIDC-12 a disabled user cannot refresh")]
    public async Task RefuseRefreshOfDisabledUser()
    {
        var tokens = await SignInAsync();
        await DisableUserAsync();

        Assert.Equal("invalid_grant", (await RefreshAsync(tokens)).Error);
    }

    [Fact(DisplayName = "OIDC-13 the next refreshed access token no longer has a removed role")]
    public async Task DropRemovedRole()
    {
        var tokens = await SignInAsync();
        await _factory.ExecuteScopeAsync(async provider =>
        {
            var assignments = provider.GetRequiredService<IGenericRepository<UserRoleAssignment>>();
            var assignment = await assignments.FetchFirstAsync(item => item.RoleId == _role.Id, default);
            assignments.Remove(assignment!);
            await provider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default);
        });

        var refreshed = await RefreshAsync(tokens);

        Assert.Equal("manager", TokenResponse.ReadClaims(tokens.AccessToken).GetProperty("role").GetString());
        Assert.False(TokenResponse.ReadClaims(refreshed.AccessToken).TryGetProperty("role", out _));
    }

    [Fact(DisplayName = "OIDC-05 a user cannot obtain a token for another application, even through a granted client")]
    public async Task RefuseOtherApplicationScope()
    {
        var url = OAuthDriver.BuildAuthorizeUrl("server", Pkce.Create(), "openid billing");

        var response = await _browser.GetAsync(url);
        var login = response.Headers.Location!.PathAndQuery;
        var signedIn = await OAuthDriver.SignInAsync(_browser, login, "ana@example.com");
        var answer = await _browser.GetAsync(signedIn.Headers.Location);

        Assert.Equal("invalid_scope", OAuthDriver.ReadQuery(answer.Headers.Location!, "error"));
    }
}
