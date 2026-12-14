using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

public sealed class ConfigurationTests : IAsyncLifetime
{
    private const string Email = "ana@example.com";

    private readonly KeyGateFactory _factory = new();

    public async ValueTask InitializeAsync()
    {
        _factory.Settings["KeyGate:AccessTokenLifetime"] = "00:02:00";
        _factory.Settings["KeyGate:RefreshTokenLifetime"] = "01:00:00";
        _factory.Settings["KeyGate:MaxFailedSignInAttempts"] = "2";
        _factory.Settings["KeyGate:LockoutDuration"] = "00:01:00";
        _factory.Settings["KeyGate:MinimumPasswordLength"] = "25";
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateClientAsync(sales, "spa");
        await _factory.CreateUserAsync(Email);
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private async Task<bool> SubmitSignInAsync(string password)
    {
        var response = await OAuthDriver.SignInAsync(_factory.CreateBrowser(), "/account/login", Email, password);
        return response.StatusCode == HttpStatusCode.Redirect;
    }

    [Fact(DisplayName = "OPS-08 the configured token lifetimes are applied")]
    public async Task ApplyLifetimes()
    {
        var tokens = await OAuthDriver.SignInForTokensAsync(_factory.CreateBrowser(), "spa", Email);
        var claims = TokenResponse.ReadClaims(tokens.AccessToken);

        _factory.Time.Advance(TimeSpan.FromMinutes(61));
        var expired = await OAuthDriver.RefreshAsync(_factory.CreateBrowser(), "spa", tokens.RefreshToken!);

        Assert.Equal(120, claims.GetProperty("exp").GetInt64() - claims.GetProperty("iat").GetInt64());
        Assert.Equal("invalid_grant", expired.Error);
    }

    [Fact(DisplayName = "OPS-08 the configured lockout is applied")]
    public async Task ApplyLockout()
    {
        await SubmitSignInAsync("a wrong password");
        await SubmitSignInAsync("a wrong password");

        var locked = await SubmitSignInAsync(KeyGateFactory.Password);
        var lockoutEnd = await _factory.ExecuteScopeAsync(async provider =>
            (await provider.GetRequiredService<UserManager<KeyGateUser>>().FindByEmailAsync(Email))!.LockoutEnd);

        // Two failures lock, for one minute: both differ from the defaults.
        Assert.False(locked);
        Assert.InRange(lockoutEnd!.Value, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(1));
    }

    [Fact(DisplayName = "OPS-08 the configured minimum password length is applied")]
    public async Task ApplyPasswordLength()
    {
        var admin = await _factory.CreateAdminClientAsync();

        var response = await admin.PostAsJsonAsync(
            "/api/admin/users", new CreateUserRequest("new@example.com", "New", "twenty-four characters.."));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
