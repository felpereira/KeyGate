using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

public sealed class AdminAccessTests : IAsyncLifetime
{
    private const string Secret = "a-secret-only-for-tests";
    private readonly KeyGateFactory _factory = new();

    public async ValueTask InitializeAsync()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        await _factory.CreateClientAsync(sales, "web");
        await _factory.CreateClientAsync(sales, "worker", Secret);
        await _factory.CreateUserAsync("ana@example.com");
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private static CreateUserRequest NewUser() => new("new@example.com", "New User", "a temporary password");

    private static async Task<HttpStatusCode> CreateAsync(HttpClient client) =>
        (await client.PostAsJsonAsync("/api/admin/users", NewUser())).StatusCode;

    [Fact(DisplayName = "ADM-01 an administrator's token executes the operation")]
    public async Task AllowAdministrator()
    {
        var client = await _factory.CreateAdminClientAsync();

        Assert.Equal(HttpStatusCode.Created, await CreateAsync(client));
    }

    [Fact(DisplayName = "ADM-02 a request without a token, or with only the session cookie, gets 401")]
    public async Task RefuseAnonymous()
    {
        var browser = _factory.CreateBrowser();
        await OAuthDriver.SignInForTokensAsync(browser, "web", "ana@example.com");

        Assert.Equal(HttpStatusCode.Unauthorized, await CreateAsync(_factory.CreateBrowser()));
        Assert.Equal(HttpStatusCode.Unauthorized, await CreateAsync(browser));
    }

    [Theory(DisplayName = "ADM-02 a token of another audience or without the admin role gets 403")]
    [InlineData("web")]
    [InlineData(KeyGateFactory.AdminClientId)]
    public async Task RefuseNonAdministrator(string clientId)
    {
        var tokens = await OAuthDriver.SignInForTokensAsync(
            _factory.CreateBrowser(), clientId, "ana@example.com", "openid");

        Assert.Equal(HttpStatusCode.Forbidden, await CreateAsync(_factory.CreateApiClient(tokens.AccessToken)));
    }

    [Fact(DisplayName = "ADM-02 a service token gets 403")]
    public async Task RefuseServiceToken()
    {
        var tokens = await OAuthDriver.RequestTokenAsync(_factory.CreateBrowser(), new()
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = "worker",
            ["client_secret"] = Secret
        });

        Assert.Equal(HttpStatusCode.Forbidden, await CreateAsync(_factory.CreateApiClient(tokens.AccessToken)));
    }

    [Fact(DisplayName = "USER-01 creating a user answers 201 without the password and marks it temporary")]
    public async Task CreateUser()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/admin/users", NewUser());
        var body = await response.Content.ReadAsStringAsync();
        var user = await response.Content.ReadFromJsonAsync<UserResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(user!.MustChangePassword);
        Assert.Equal("new@example.com", user.Email);
        using var json = System.Text.Json.JsonDocument.Parse(body);
        Assert.Equal(
            ["id", "email", "displayName", "isDisabled", "mustChangePassword"],
            json.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.DoesNotContain("a temporary password", body, StringComparison.Ordinal);
    }
}
