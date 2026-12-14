using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using KeyGate.Core.Entities;
using KeyGate.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.EntityFrameworkCore.Models;

namespace KeyGate.Tests.Integration;

public sealed class ErrorHandlingTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();
    private HttpClient _admin = null!;

    public async ValueTask InitializeAsync() => _admin = await _factory.CreateAdminClientAsync();

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    /// <summary>Makes every later use of an entity fail with a database error.</summary>
    private Task BreakTableAsync<T>() =>
        _factory.ExecuteScopeAsync(async provider =>
        {
            var database = provider.GetRequiredService<KeyGateDbContext>();
            var table = database.Model.FindEntityType(typeof(T))!.GetTableName();
            var sql = $"ALTER TABLE \"{table}\" RENAME TO \"{table}_gone\"";
            await database.Database.ExecuteSqlRawAsync(sql);
        });

    private void AssertLogged(params string[] parts) =>
        Assert.Contains(
            _factory.Logs.Entries,
            entry => parts.All(part => entry.Contains(part, StringComparison.OrdinalIgnoreCase)));

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact(DisplayName = "ERR-01 an unexpected failure of the admin API answers 500 with a trace id and no detail")]
    public async Task HideUnexpectedFailure()
    {
        await BreakTableAsync<AuditEntry>();

        var response = await _admin.GetAsync("/api/admin/audit-entries");
        var problem = await ReadProblemAsync(response);
        var body = problem.GetRawText();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.NotEmpty(problem.GetProperty("traceId").GetString()!);
        Assert.DoesNotContain("no such table", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.Ordinal);
        AssertLogged("Unexpected failure", problem.GetProperty("traceId").GetString()!, "no such table");
    }

    [Fact(DisplayName = "ERR-01 a refused request is not logged as a failure")]
    public async Task KeepRefusalsOutOfErrorLog()
    {
        var response = await _admin.PostAsJsonAsync("/api/admin/applications", new { key = "x", name = "X" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(_factory.Logs.Entries, entry => entry.Contains("Unexpected failure", StringComparison.Ordinal));
    }

    [Theory(DisplayName = "ERR-02 validation, not found and conflict answer ProblemDetails")]
    [InlineData("""{"key":"x","name":"X"}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"key":"keygate","name":"X"}""", HttpStatusCode.Conflict)]
    [InlineData("not json", HttpStatusCode.BadRequest)]
    public async Task AnswerProblem(string body, HttpStatusCode status)
    {
        var response = await _admin.PostAsync(
            "/api/admin/applications", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));
        var problem = await ReadProblemAsync(response);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
    }

    [Fact(DisplayName = "ERR-02 a missing resource, a missing route and a missing token answer ProblemDetails")]
    public async Task AnswerProblemWithoutBody()
    {
        var missing = await _admin.GetAsync($"/api/admin/users/{Guid.NewGuid()}");
        var route = await _admin.GetAsync("/api/admin/nothing");
        var anonymous = await _factory.CreateBrowser().GetAsync("/api/admin/users");

        Assert.Equal(404, (await ReadProblemAsync(missing)).GetProperty("status").GetInt32());
        Assert.Equal(404, (await ReadProblemAsync(route)).GetProperty("status").GetInt32());
        Assert.Equal(401, (await ReadProblemAsync(anonymous)).GetProperty("status").GetInt32());
    }

    [Fact(DisplayName = "ERR-03 an unexpected failure of an OAuth endpoint keeps the OAuth error format")]
    public async Task KeepOAuthFormatOnFailure()
    {
        await BreakTableAsync<KeyGateClient>();

        var response = await _factory.CreateBrowser().PostAsync(
            "/connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = "worker",
                ["client_secret"] = "secret"
            }));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("server_error", body.GetProperty("error").GetString());
        Assert.NotEmpty(body.GetProperty("error_description").GetString()!);
        Assert.DoesNotContain("no such table", body.GetRawText(), StringComparison.OrdinalIgnoreCase);
        AssertLogged("Unexpected failure", "no such table");
    }

    [Fact(DisplayName = "ERR-03 an ordinary OAuth error is not turned into ProblemDetails")]
    public async Task KeepOAuthError()
    {
        var refused = await OAuthDriver.RequestTokenAsync(_factory.CreateBrowser(), new()
        {
            ["grant_type"] = "password",
            ["client_id"] = "keygate-admin"
        });

        Assert.Equal("unsupported_grant_type", refused.Error);
        Assert.False(refused.Body.TryGetProperty("title", out _));
    }

    [Fact(DisplayName = "ERR-01 a failing page shows a generic message")]
    public async Task HidePageFailure()
    {
        var browser = _factory.CreateBrowser();
        var page = await browser.GetStringAsync("/account/login");
        await BreakTableAsync<KeyGateUser>();

        var response = await browser.PostAsync("/account/login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Email"] = "ana@example.com",
                ["Password"] = KeyGateFactory.Password,
                ["__RequestVerificationToken"] = OAuthDriver.ReadAntiforgeryToken(page)
            }));
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Algo deu errado", body);
        Assert.DoesNotContain("no such table", body, StringComparison.OrdinalIgnoreCase);
    }
}
