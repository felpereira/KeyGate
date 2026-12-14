using System.Net;

namespace KeyGate.Tests.Integration;

public sealed class HealthTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();
    private HttpClient _client = null!;

    public ValueTask InitializeAsync()
    {
        _client = _factory.CreateBrowser();
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [Fact(DisplayName = "OPS-05 liveness answers 200 while the database is down")]
    public async Task ReportAlive()
    {
        _factory.Outage.IsActive = true;

        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health/live")).StatusCode);
    }

    [Fact(DisplayName = "OPS-06 readiness answers 200 or 503 without any detail")]
    public async Task ReportReadiness()
    {
        var ready = await _client.GetAsync("/health/ready");
        _factory.Outage.IsActive = true;
        var down = await _client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, down.StatusCode);
        Assert.Equal("Unhealthy", await down.Content.ReadAsStringAsync());
    }
}
