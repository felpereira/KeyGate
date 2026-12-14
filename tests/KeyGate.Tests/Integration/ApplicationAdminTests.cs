using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

public sealed class ApplicationAdminTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();
    private HttpClient _admin = null!;

    public async ValueTask InitializeAsync() => _admin = await _factory.CreateAdminClientAsync();

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private async Task<HttpStatusCode> CreateAsync(string key, string name = "Name") =>
        (await _admin.PostAsJsonAsync("/api/admin/applications", new CreateApplicationRequest(key, name))).StatusCode;

    private async Task<IReadOnlyList<UserRoleResponse>> ReadRolesAsync(Guid userId) =>
        (await _admin.GetFromJsonAsync<UserDetailResponse>($"/api/admin/users/{userId}"))!.Roles;

    [Fact(DisplayName = "APP-01 an application is created with a unique key")]
    public async Task CreateApplication()
    {
        Assert.Equal(HttpStatusCode.Created, await CreateAsync("sales-2"));
        Assert.Equal(HttpStatusCode.Conflict, await CreateAsync("sales-2"));
        Assert.Equal(HttpStatusCode.Conflict, await CreateAsync("keygate"));
    }

    [Theory(DisplayName = "APP-01 an invalid or reserved key answers 400")]
    [InlineData("ab")]
    [InlineData("Sales")]
    [InlineData("with space")]
    [InlineData("openid")]
    [InlineData("sales\n")]
    [InlineData("keygate\n")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task RefuseInvalidKey(string key) =>
        Assert.Equal(HttpStatusCode.BadRequest, await CreateAsync(key));

    [Fact(DisplayName = "APP-02 applications are listed, fetched and renamed without changing the key")]
    public async Task ManageApplication()
    {
        var sales = await _admin.AddApplicationAsync("sales");

        await _admin.PutAsJsonAsync(
            $"/api/admin/applications/{sales.Id}", new { name = "Sales team", key = "other" });
        var fetched = await _admin.GetFromJsonAsync<ApplicationResponse>($"/api/admin/applications/{sales.Id}");
        var page = await _admin.GetFromJsonAsync<PagedResult<ApplicationResponse>>("/api/admin/applications");

        Assert.Equal(("sales", "Sales team"), (fetched!.Key, fetched.Name));
        Assert.Equal(["keygate", "sales"], page!.Items.Select(item => item.Key));
        Assert.Equal(
            HttpStatusCode.NotFound, (await _admin.GetAsync($"/api/admin/applications/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact(DisplayName = "ROLE-01 a role name repeats across applications but not within one")]
    public async Task CreateRoles()
    {
        var sales = await _admin.AddApplicationAsync("sales");
        var billing = await _admin.AddApplicationAsync("billing");
        await _admin.AddRoleAsync(sales.Id, "manager");

        var elsewhere = await _admin.AddRoleAsync(billing.Id, "manager");
        var repeated = await _admin.PostAsJsonAsync(
            $"/api/admin/applications/{sales.Id}/roles", new CreateRoleRequest("Manager"));

        Assert.Equal(billing.Id, elsewhere.ApplicationId);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
    }

    [Fact(DisplayName = "ROLE-02 assigning and removing a role can be repeated without error")]
    public async Task AssignAndRemoveRole()
    {
        var sales = await _admin.AddApplicationAsync("sales");
        var role = await _admin.AddRoleAsync(sales.Id, "manager");
        var user = await _admin.AddUserAsync("ana@example.com");
        var url = $"/api/admin/users/{user.Id}/roles/{role.Id}";

        var assigned = new[] { await _admin.PutAsync(url, null), await _admin.PutAsync(url, null) };
        var afterAssign = await ReadRolesAsync(user.Id);
        var removed = new[] { await _admin.DeleteAsync(url), await _admin.DeleteAsync(url) };
        var afterRemove = await ReadRolesAsync(user.Id);

        Assert.All(assigned.Concat(removed), response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
        Assert.Equal("manager", Assert.Single(afterAssign).Name);
        Assert.Empty(afterRemove);
    }
}
