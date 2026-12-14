using KeyGate.Core.Dtos;
using KeyGate.SampleClient;

namespace KeyGate.Tests.Integration;

public sealed class SampleClientTests : IAsyncLifetime
{
    private const string Email = "ana@example.com";
    private const string Redirect = "http://localhost:7890/callback";

    private readonly KeyGateFactory _factory = new();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [Fact(DisplayName = "DOC-01 the console sample completes code with PKCE, renewal and client credentials")]
    public async Task RunSample()
    {
        // Registered as the README tells: a native public client and a service client.
        var admin = await _factory.CreateAdminClientAsync();
        var shop = await admin.AddApplicationAsync("sample");
        var clients = $"/api/admin/applications/{shop.Id}/clients";
        await admin.PostForAsync<CreatedClientResponse>(clients, new ClientDefinition(
            "sample-console", "Sample console", "public", "native", ["authorization_code", "refresh_token"],
            [Redirect], [], []));
        var service = await admin.PostForAsync<CreatedClientResponse>(
            clients, ClientDefinitions.Service("sample-worker"));
        await _factory.CreateUserAsync(Email);
        var output = new StringWriter();
        var browser = _factory.CreateBrowser();
        var flow = new SampleFlow(
            _factory.CreateBrowser(),
            new SampleSettings(
                new Uri("https://localhost/"), "sample-console", new Uri(Redirect), "sample-worker",
                service.ClientSecret),
            output);

        var signedIn = await flow.SignInAsync(
            async (url, cancellationToken) =>
            {
                var response = await browser.GetAsync(url.PathAndQuery, cancellationToken);
                var submitted = await OAuthDriver.SignInAsync(browser, response.Headers.Location!.PathAndQuery, Email);
                return (await browser.GetAsync(submitted.Headers.Location, cancellationToken)).Headers.Location!;
            },
            default);
        var renewed = await flow.RefreshAsync(signedIn.RefreshToken!, default);
        var worker = await flow.RequestServiceTokenAsync(default);

        Assert.NotEqual(signedIn.RefreshToken, renewed.RefreshToken);
        Assert.Equal("sample-worker", TokenResponse.ReadClaims(worker.AccessToken).GetProperty("sub").GetString());
        Assert.Equal(3, output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.DoesNotContain(renewed.AccessToken, output.ToString(), StringComparison.Ordinal);
    }
}
