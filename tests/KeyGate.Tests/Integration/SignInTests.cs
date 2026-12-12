using System.Net;
using KeyGate.Core.Entities;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

public sealed class SignInTests : IAsyncLifetime
{
    private const string Failure = "E-mail ou senha inválidos.";
    private readonly KeyGateFactory _factory = new();
    private KeyGateUser _user = null!;

    public async ValueTask InitializeAsync() => _user = await _factory.CreateUserAsync("ana@example.com");

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private async Task<(bool SignedIn, string Page)> TryAsync(
        string email = "ana@example.com", string password = KeyGateFactory.Password)
    {
        var response = await OAuthDriver.SignInAsync(_factory.CreateBrowser(), "/account/login", email, password);
        var signedIn = response.StatusCode == HttpStatusCode.Redirect
            && response.Headers.TryGetValues("Set-Cookie", out var cookies)
            && cookies.Any(cookie => cookie.StartsWith("keygate.session=", StringComparison.Ordinal));
        return (signedIn, WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
    }

    private Task<KeyGateUser> ChangeUserAsync(Func<UserManager<KeyGateUser>, KeyGateUser, Task> change) =>
        _factory.ExecuteScopeAsync(async provider =>
        {
            var users = provider.GetRequiredService<UserManager<KeyGateUser>>();
            var user = (await users.FindByIdAsync(_user.Id.ToString()))!;
            await change(users, user);
            return user;
        });

    private Task<KeyGateUser> FetchUserAsync() => ChangeUserAsync((_, _) => Task.CompletedTask);

    [Theory(DisplayName = "LOGIN-03 an unknown e-mail or a wrong password shows the same message without a session")]
    [InlineData("nobody@example.com", KeyGateFactory.Password)]
    [InlineData("ana@example.com", "not the password at all")]
    public async Task RefuseBadCredentials(string email, string password)
    {
        var (signedIn, page) = await TryAsync(email, password);

        Assert.False(signedIn);
        Assert.Contains(Failure, page, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "LOGIN-03 a disabled account shows the same message without a session")]
    public async Task RefuseDisabledAccount()
    {
        await ChangeUserAsync((users, user) =>
        {
            user.IsDisabled = true;
            return users.UpdateAsync(user);
        });

        var (signedIn, page) = await TryAsync();

        Assert.False(signedIn);
        Assert.Contains(Failure, page, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "LOGIN-04 five failures lock the account for 15 minutes, even for the right password")]
    public async Task LockAfterFiveFailures()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await TryAsync(password: "not the password at all");
        }

        var (signedIn, page) = await TryAsync();
        var lockoutEnd = (await FetchUserAsync()).LockoutEnd!.Value;

        Assert.False(signedIn);
        Assert.Contains(Failure, page, StringComparison.Ordinal);
        Assert.InRange(lockoutEnd, DateTimeOffset.UtcNow.AddMinutes(14), DateTimeOffset.UtcNow.AddMinutes(15));

        await ChangeUserAsync((users, user) => users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddSeconds(-1)));
        Assert.True((await TryAsync()).SignedIn);
    }

    [Fact(DisplayName = "LOGIN-04 failures that race for the counter are all counted")]
    public async Task CountRacingFailures()
    {
        await using var first = _factory.Services.CreateAsyncScope();
        await first.ServiceProvider.GetRequiredService<UserManager<KeyGateUser>>().FindByIdAsync(_user.Id.ToString());
        await TryAsync(password: "not the password at all");

        await first.ServiceProvider.GetRequiredService<ISignInService>()
            .CheckCredentialsAsync("ana@example.com", "another wrong password", default);

        Assert.Equal(2, (await FetchUserAsync()).AccessFailedCount);
    }

    [Fact(DisplayName = "LOGIN-05 a successful sign-in resets the failure counter")]
    public async Task ResetCounter()
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            await TryAsync(password: "not the password at all");
        }

        var (signedIn, _) = await TryAsync();

        Assert.True(signedIn);
        Assert.Equal(0, (await FetchUserAsync()).AccessFailedCount);
    }
}
