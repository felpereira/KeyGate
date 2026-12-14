using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

public sealed class ClientAdminTests : IAsyncLifetime
{
    private const string Email = "ana@example.com";

    private readonly KeyGateFactory _factory = new();
    private HttpClient _admin = null!;
    private Guid _sales;

    public async ValueTask InitializeAsync()
    {
        _admin = await _factory.CreateAdminClientAsync();
        _sales = (await _admin.AddApplicationAsync("sales")).Id;
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<CreatedClientResponse> AddAsync(ClientDefinition definition) =>
        _admin.PostForAsync<CreatedClientResponse>($"/api/admin/applications/{_sales}/clients", definition);

    private async Task<HttpStatusCode> TryAddAsync(ClientDefinition definition) =>
        (await _admin.PostAsJsonAsync($"/api/admin/applications/{_sales}/clients", definition)).StatusCode;

    private Task<TokenResponse> RequestServiceTokenAsync(string clientId, string secret) =>
        OAuthDriver.RequestTokenAsync(_factory.CreateBrowser(), new()
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = clientId,
            ["client_secret"] = secret
        });

    [Fact(DisplayName = "CLI-01 a created client signs users in and PKCE is required of it")]
    public async Task CreatePublicClient()
    {
        var created = await AddAsync(ClientDefinitions.Spa("spa"));
        await _factory.CreateUserAsync(Email);

        var tokens = await OAuthDriver.SignInForTokensAsync(_factory.CreateBrowser(), "spa", Email);
        var withoutPkce = await _factory.CreateBrowser().GetAsync(
            "/connect/authorize?response_type=code&client_id=spa&scope=openid"
            + $"&redirect_uri={Uri.EscapeDataString(KeyGateFactory.RedirectUri)}");

        Assert.Null(created.ClientSecret);
        Assert.Equal(["authorization_code", "refresh_token"], created.Client.Flows);
        Assert.Equal([KeyGateFactory.PostLogoutRedirectUri], created.Client.PostLogoutRedirectUris);
        Assert.NotNull(tokens.RefreshToken);
        Assert.Contains(
            "invalid_request",
            withoutPkce.Headers.Location?.ToString() ?? await withoutPkce.Content.ReadAsStringAsync());
    }

    [Fact(DisplayName = "CLI-02 a generated secret is returned once and rotation invalidates the previous one")]
    public async Task RotateSecret()
    {
        var created = await AddAsync(ClientDefinitions.Service("worker"));
        var first = await RequestServiceTokenAsync("worker", created.ClientSecret!);

        var rotated = await _admin.PostForAsync<ClientSecretResponse>(
            $"/api/admin/clients/{created.Client.Id}/rotate-secret", new { });
        var old = await RequestServiceTokenAsync("worker", created.ClientSecret!);
        var current = await RequestServiceTokenAsync("worker", rotated.ClientSecret);

        Assert.Equal((HttpStatusCode.OK, "invalid_client", HttpStatusCode.OK), (first.Status, old.Error, current.Status));
        Assert.True(created.ClientSecret!.Length >= 32);
        Assert.NotEqual(created.ClientSecret, rotated.ClientSecret);
    }

    [Fact(DisplayName = "CLI-02 a public client has no secret to rotate")]
    public async Task RefuseRotationOfPublicClient()
    {
        var created = await AddAsync(ClientDefinitions.Spa("spa"));

        var response = await _admin.PostAsync($"/api/admin/clients/{created.Client.Id}/rotate-secret", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory(DisplayName = "CLI-03 a URI that is relative, has a fragment or is unsafe answers 400")]
    [InlineData("/callback", "web")]
    [InlineData("https://app.example/callback#part", "web")]
    [InlineData("https://app.example/callback#", "web")]
    [InlineData("http://app.example/callback", "web")]
    [InlineData("http://localhost.example/callback", "native")]
    [InlineData("com.example.app:/callback", "web")]
    [InlineData("javascript:alert(1)", "native")]
    public async Task RefuseUri(string uri, string applicationType)
    {
        var redirect = ClientDefinitions.Spa("spa") with { ApplicationType = applicationType, RedirectUris = [uri] };
        var signedOut = ClientDefinitions.Spa("spa") with
        {
            ApplicationType = applicationType,
            PostLogoutRedirectUris = [uri]
        };

        Assert.Equal(HttpStatusCode.BadRequest, await TryAddAsync(redirect));
        Assert.Equal(HttpStatusCode.BadRequest, await TryAddAsync(signedOut));
    }

    [Fact(DisplayName = "CLI-03 loopback http and a native custom scheme are accepted")]
    public async Task AcceptLoopbackAndCustomScheme()
    {
        var web = ClientDefinitions.Spa("web-dev") with { RedirectUris = ["http://localhost:5173/callback"] };
        var mobile = ClientDefinitions.Spa("mobile") with
        {
            ApplicationType = "native",
            RedirectUris = ["com.example.app:/callback", "http://127.0.0.1/callback"]
        };

        Assert.Equal(HttpStatusCode.Created, await TryAddAsync(web));
        Assert.Equal(HttpStatusCode.Created, await TryAddAsync(mobile));
    }

    [Fact(DisplayName = "CLI-03 a public client asking for client credentials answers 400")]
    public async Task RefusePublicServiceClient() =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            await TryAddAsync(ClientDefinitions.Service("worker") with { Type = "public" }));

    // SQL Server compares the column without case, so the second one would break its unique index.
    [Fact(DisplayName = "CLI-01 a client id that differs only in case answers 409")]
    public async Task RefuseClientIdInAnotherCase()
    {
        await AddAsync(ClientDefinitions.Spa("spa"));

        Assert.Equal(HttpStatusCode.Conflict, await TryAddAsync(ClientDefinitions.Spa("Spa")));
    }

    [Fact(DisplayName = "CLI-01 a taken client id answers 409 and an inconsistent definition 400")]
    public async Task RefuseInconsistentDefinitions()
    {
        await AddAsync(ClientDefinitions.Spa("spa"));

        Assert.Equal(HttpStatusCode.Conflict, await TryAddAsync(ClientDefinitions.Spa("spa")));
        ClientDefinition[] invalid =
        [
            ClientDefinitions.Spa(Guid.NewGuid().ToString()),
            ClientDefinitions.Spa("spa\n"),
            ClientDefinitions.Spa("x1") with { RedirectUris = [] },
            ClientDefinitions.Spa("x2") with { Flows = ["password"] },
            ClientDefinitions.Spa("x3") with { GrantedApplicationKeys = ["keygate"] },
            ClientDefinitions.Service("x4") with { Flows = ["client_credentials", "refresh_token"] },
            ClientDefinitions.Service("x5") with { GrantedApplicationKeys = ["missing"] }
        ];
        foreach (var definition in invalid)
        {
            Assert.Equal(HttpStatusCode.BadRequest, await TryAddAsync(definition));
        }
    }
}
