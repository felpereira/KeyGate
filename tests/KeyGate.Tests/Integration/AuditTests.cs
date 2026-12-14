using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using KeyGate.Repository;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

public sealed class AuditTests : IAsyncLifetime
{
    private const string TemporaryPassword = "a temporary password";
    private readonly KeyGateFactory _factory = new();
    private HttpClient _admin = null!;

    public async ValueTask InitializeAsync() => _admin = await _factory.CreateAdminClientAsync();

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private async Task<UserResponse> CreateUserAsync(string email)
    {
        var response = await _admin.PostAsJsonAsync(
            "/api/admin/users", new CreateUserRequest(email, "New User", TemporaryPassword));
        return (await response.Content.ReadFromJsonAsync<UserResponse>())!;
    }

    private async Task<PagedResult<AuditEntryResponse>> ListAsync(string query = "") =>
        (await _admin.GetFromJsonAsync<PagedResult<AuditEntryResponse>>("/api/admin/audit-entries" + query))!;

    [Fact(DisplayName = "AUD-01 an administrative change records actor, action, target, UTC time and IP")]
    public async Task RecordAdministrativeChange()
    {
        var created = await CreateUserAsync("new@example.com");
        var adminId = await _factory.ExecuteScopeAsync(async provider => (await provider
            .GetRequiredService<UserManager<KeyGateUser>>().FindByEmailAsync(KeyGateFactory.AdminEmail))!.Id);

        var entry = Assert.Single((await ListAsync()).Items, item => item.Action == "user.created");

        Assert.Equal(adminId, entry.ActorUserId);
        Assert.Equal("user", entry.TargetType);
        Assert.Equal(created.Id.ToString(), entry.TargetId);
        Assert.Equal(ClientAddressFilter.DefaultAddress, entry.IpAddress);
        // Without the offset a caller reads the value as its own local time.
        Assert.Equal(DateTimeKind.Utc, entry.OccurredAtUtc.Kind);
        Assert.InRange(entry.OccurredAtUtc, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
    }

    [Fact(DisplayName = "AUD-03 audit records hold no password, hash or token")]
    public async Task KeepSecretsOut()
    {
        await CreateUserAsync("new@example.com");

        var body = await _admin.GetStringAsync("/api/admin/audit-entries");

        Assert.DoesNotContain(TemporaryPassword, body, StringComparison.Ordinal);
        Assert.DoesNotContain(_admin.DefaultRequestHeaders.Authorization!.Parameter!, body, StringComparison.Ordinal);
        Assert.DoesNotContain("AQAAAA", body, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "AUD-04 entries are listed newest first, in pages of 20 by default and at most 100")]
    public async Task ListNewestFirst()
    {
        var older = await CreateUserAsync("older@example.com");
        var newer = await CreateUserAsync("newer@example.com");

        var all = await ListAsync();
        var second = await ListAsync("?page=2&pageSize=1");

        Assert.Equal(20, all.PageSize);
        Assert.Equal(
            [newer.Id.ToString(), older.Id.ToString()],
            all.Items.Where(item => item.Action == "user.created").Select(item => item.TargetId));
        Assert.Equal(older.Id.ToString(), Assert.Single(second.Items).TargetId);
        Assert.Equal(HttpStatusCode.BadRequest, (await _admin.GetAsync("/api/admin/audit-entries?pageSize=101")).StatusCode);
    }

    [Fact(DisplayName = "AUD-06 an action whose audit entry cannot be written is not applied")]
    public async Task RejectUnauditedAction()
    {
        await _factory.ExecuteScopeAsync(provider => provider.GetRequiredService<KeyGateDbContext>()
            .Database.ExecuteSqlRawAsync("DROP TABLE AuditEntries"));

        var response = await _admin.PostAsJsonAsync(
            "/api/admin/users", new CreateUserRequest("new@example.com", "New User", TemporaryPassword));
        var user = await _factory.ExecuteScopeAsync(provider =>
            provider.GetRequiredService<UserManager<KeyGateUser>>().FindByEmailAsync("new@example.com"));

        Assert.False(response.IsSuccessStatusCode);
        Assert.Null(user);
    }
}
