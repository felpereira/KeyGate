using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

public sealed class ClientLifecycleTests : IAsyncLifetime
{
    private const string Email = "ana@example.com";

    private readonly KeyGateFactory _factory = new();
    private HttpClient _admin = null!;
    private ApplicationResponse _sales = null!;

    public async ValueTask InitializeAsync()
    {
        _admin = await _factory.CreateAdminClientAsync();
        _sales = await _admin.AddApplicationAsync("sales");
        await _factory.CreateUserAsync(Email);
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<CreatedClientResponse> AddAsync(ClientDefinition definition) =>
        _admin.PostForAsync<CreatedClientResponse>($"/api/admin/applications/{_sales.Id}/clients", definition);

    private async Task SwitchAsync(string resource, Guid id, string action) =>
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await _admin.PostAsync($"/api/admin/{resource}/{id}/{action}", null)).StatusCode);

    private async Task<TokenResponse> SignInAsync(HttpClient browser) =>
        await OAuthDriver.SignInForTokensAsync(browser, "spa", Email);

    private async Task<string> ReadAuthorizeOutcomeAsync(HttpClient browser)
    {
        var response = await browser.GetAsync(
            OAuthDriver.BuildAuthorizeUrl("spa", Pkce.Create(), "openid"));
        return response.Headers.Location?.ToString() ?? await response.Content.ReadAsStringAsync();
    }

    private Task<TokenResponse> RequestServiceTokenAsync(string secret, string? scope = null)
    {
        var fields = new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = "worker",
            ["client_secret"] = secret
        };
        if (scope is not null)
        {
            fields["scope"] = scope;
        }

        return OAuthDriver.RequestTokenAsync(_factory.CreateBrowser(), fields);
    }

    [Fact(DisplayName = "CLI-04 clients are listed, fetched and updated without ever showing the secret")]
    public async Task ManageClient()
    {
        var service = await AddAsync(ClientDefinitions.Service("worker"));
        var url = $"/api/admin/clients/{service.Client.Id}";

        var update = await _admin.PutAsJsonAsync(url, new UpdateClientRequest(
            "Nightly worker", "web", ["client_credentials"], [], [], []));
        var fetched = await _admin.GetStringAsync(url);
        var page = await _admin.GetStringAsync("/api/admin/clients");
        var after = await RequestServiceTokenAsync(service.ClientSecret!);

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Contains("Nightly worker", fetched);
        Assert.Contains("\"totalCount\":2", page);
        Assert.DoesNotContain("secret", fetched + page + await update.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK, after.Status);
        Assert.Equal(
            HttpStatusCode.NotFound, (await _admin.GetAsync($"/api/admin/clients/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact(DisplayName = "CLI-04 a service client gets another application's scope only after it is granted")]
    public async Task GrantScope()
    {
        await _admin.AddApplicationAsync("billing");
        var service = await AddAsync(ClientDefinitions.Service("worker"));
        var before = await RequestServiceTokenAsync(service.ClientSecret!, "billing");

        await _admin.PutAsJsonAsync($"/api/admin/clients/{service.Client.Id}", new UpdateClientRequest(
            "worker", "web", ["client_credentials"], [], [], ["billing"]));
        var after = await RequestServiceTokenAsync(service.ClientSecret!, "billing");

        Assert.Equal("invalid_request", before.Error);
        Assert.Equal("billing", TokenResponse.ReadClaims(after.AccessToken).GetProperty("aud").GetString());
    }

    [Fact(DisplayName = "CLI-05 a deactivated client is refused everywhere and its refresh tokens die")]
    public async Task DeactivateClient()
    {
        var spa = await AddAsync(ClientDefinitions.Spa("spa"));
        var browser = _factory.CreateBrowser();
        var tokens = await SignInAsync(browser);

        await SwitchAsync("clients", spa.Client.Id, "deactivate");
        var refresh = await OAuthDriver.RefreshAsync(_factory.CreateBrowser(), "spa", tokens.RefreshToken!);
        var authorize = await ReadAuthorizeOutcomeAsync(browser);
        var logout = await browser.GetAsync("/connect/logout?client_id=spa");
        await SwitchAsync("clients", spa.Client.Id, "activate");
        var oldRefresh = await OAuthDriver.RefreshAsync(_factory.CreateBrowser(), "spa", tokens.RefreshToken!);
        var renewed = await SignInAsync(_factory.CreateBrowser());

        Assert.NotNull(refresh.Error);
        Assert.Contains("unauthorized_client", authorize);
        Assert.Equal(HttpStatusCode.BadRequest, logout.StatusCode);
        Assert.Equal("invalid_grant", oldRefresh.Error);
        Assert.NotNull(renewed.RefreshToken);
    }

    [Fact(DisplayName = "CLI-05 a deactivated service client gets no token")]
    public async Task DeactivateServiceClient()
    {
        var service = await AddAsync(ClientDefinitions.Service("worker"));
        await SwitchAsync("clients", service.Client.Id, "deactivate");

        var refused = await RequestServiceTokenAsync(service.ClientSecret!);

        Assert.Equal("invalid_client", refused.Error);
    }

    [Fact(DisplayName = "APP-03 a deactivated application's clients are deactivated until it is reactivated")]
    public async Task DeactivateApplication()
    {
        await AddAsync(ClientDefinitions.Spa("spa"));
        var service = await AddAsync(ClientDefinitions.Service("worker"));
        var browser = _factory.CreateBrowser();
        var tokens = await SignInAsync(browser);

        await SwitchAsync("applications", _sales.Id, "deactivate");
        var refresh = await OAuthDriver.RefreshAsync(_factory.CreateBrowser(), "spa", tokens.RefreshToken!);
        var authorize = await ReadAuthorizeOutcomeAsync(browser);
        var serviceRefused = await RequestServiceTokenAsync(service.ClientSecret!);
        await SwitchAsync("applications", _sales.Id, "activate");
        var serviceAllowed = await RequestServiceTokenAsync(service.ClientSecret!);
        var oldRefresh = await OAuthDriver.RefreshAsync(_factory.CreateBrowser(), "spa", tokens.RefreshToken!);

        Assert.NotNull(refresh.Error);
        Assert.Contains("unauthorized_client", authorize);
        Assert.Equal("invalid_client", serviceRefused.Error);
        Assert.Equal(HttpStatusCode.OK, serviceAllowed.Status);
        Assert.Equal("invalid_grant", oldRefresh.Error);
    }

    [Fact(DisplayName = "ROLE-03 deleting a role removes it from every user")]
    public async Task DeleteRole()
    {
        var role = await _admin.AddRoleAsync(_sales.Id, "manager");
        var users = new[] { await _admin.AddUserAsync("one@example.com"), await _admin.AddUserAsync("two@example.com") };
        foreach (var user in users)
        {
            await _admin.PutAsync($"/api/admin/users/{user.Id}/roles/{role.Id}", null);
        }

        var deleted = await _admin.DeleteAsync($"/api/admin/roles/{role.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        foreach (var user in users)
        {
            var detail = await _admin.GetFromJsonAsync<UserDetailResponse>($"/api/admin/users/{user.Id}");
            Assert.Empty(detail!.Roles);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await _admin.DeleteAsync($"/api/admin/roles/{role.Id}")).StatusCode);
    }
}
