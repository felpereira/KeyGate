using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Service;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

public sealed class AdminGuardTests : IAsyncLifetime
{
    private const string Second = "second@example.com";

    private readonly KeyGateFactory _factory = new();
    private HttpClient _admin = null!;
    private Guid _first;
    private ApplicationResponse _keyGate = null!;
    private RoleResponse _adminRole = null!;

    public async ValueTask InitializeAsync()
    {
        _admin = await _factory.CreateAdminClientAsync();
        _first = (await _admin.GetFromJsonAsync<PagedResult<UserResponse>>("/api/admin/users"))!.Items.Single().Id;
        _keyGate = (await _admin.GetFromJsonAsync<PagedResult<ApplicationResponse>>("/api/admin/applications"))!
            .Items.Single();
        _adminRole = (await _admin.GetFromJsonAsync<List<RoleResponse>>(
            $"/api/admin/applications/{_keyGate.Id}/roles"))!.Single();
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private string RoleUrl(Guid userId) => $"/api/admin/users/{userId}/roles/{_adminRole.Id}";

    private async Task<Guid> AddSecondAdminAsync()
    {
        // Created with the password the sign-in driver types.
        var user = await _factory.CreateUserAsync(Second);
        await _admin.PutAsync(RoleUrl(user.Id), null);
        return user.Id;
    }

    private async Task<HttpStatusCode> DeactivateAsync(Guid userId) =>
        (await _admin.PostAsync($"/api/admin/users/{userId}/deactivate", null)).StatusCode;

    private async Task<ClientResponse> ReadAdminClientAsync() =>
        (await _admin.GetFromJsonAsync<PagedResult<ClientResponse>>("/api/admin/clients"))!.Items.Single();

    private static UpdateClientRequest CreateUpdate(string[] flows, string[] redirectUris) =>
        new("KeyGate administration", "web", flows, redirectUris, [], []);

    [Fact(DisplayName = "ADM-03 the last active administrator cannot be deactivated or demoted")]
    public async Task ProtectLastAdmin()
    {
        var deactivation = await DeactivateAsync(_first);
        var demotion = await _admin.DeleteAsync(RoleUrl(_first));
        var detail = await _admin.GetFromJsonAsync<UserDetailResponse>($"/api/admin/users/{_first}");

        Assert.Equal(HttpStatusCode.Conflict, deactivation);
        Assert.Equal(HttpStatusCode.Conflict, demotion.StatusCode);
        Assert.False(detail!.IsDisabled);
        Assert.Equal("admin", Assert.Single(detail.Roles).Name);
    }

    [Fact(DisplayName = "ADM-04 a removal that raced with another one keeps an administrator")]
    public async Task KeepOneAdminUnderRace()
    {
        var second = await AddSecondAdminAsync();
        await using var slower = _factory.Services.CreateAsyncScope();
        var provider = slower.ServiceProvider;
        var unitOfWork = new RacingUnitOfWork(
            provider.GetRequiredService<IUnitOfWork>(),
            () => _factory.ExecuteScopeAsync(other =>
                other.GetRequiredService<IUserAccessService>().DeactivateUserAsync(second, default)));
        var guard = ActivatorUtilities.CreateInstance<AdminGuard>(provider, unitOfWork);
        var access = ActivatorUtilities.CreateInstance<UserAccessService>(provider, (IAdminGuard)guard);

        await Assert.ThrowsAsync<ConflictException>(() => access.DeactivateUserAsync(_first, default));
        var active = await _factory.ExecuteScopeAsync(other =>
            other.GetRequiredService<IAdminDirectory>().ListActiveAdminIdsAsync(default));

        Assert.Equal([_first], active);
    }

    [Fact(DisplayName = "ADM-05 the KeyGate application and its admin role cannot be removed")]
    public async Task ProtectApplicationAndRole()
    {
        var application = await _admin.PostAsync($"/api/admin/applications/{_keyGate.Id}/deactivate", null);
        var role = await _admin.DeleteAsync($"/api/admin/roles/{_adminRole.Id}");

        Assert.Equal(HttpStatusCode.Conflict, application.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, role.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _admin.GetAsync("/api/admin/users")).StatusCode);
    }

    [Fact(DisplayName = "ADM-05 no update or deactivation may leave KeyGate without an administrative client")]
    public async Task ProtectAdminClient()
    {
        var client = await ReadAdminClientAsync();
        var url = $"/api/admin/clients/{client.Id}";

        var deactivation = await _admin.PostAsync($"{url}/deactivate", null);
        var withoutFlow = await _admin.PutAsJsonAsync(url, CreateUpdate([], []));
        var serviceOnly = await _admin.PutAsJsonAsync(url, CreateUpdate(["client_credentials"], []));
        var after = await ReadAdminClientAsync();

        Assert.Equal(HttpStatusCode.Conflict, deactivation.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, withoutFlow.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, serviceOnly.StatusCode);
        Assert.False(after.IsDisabled);
        Assert.Equal(client.Flows, after.Flows);
    }

    [Fact(DisplayName = "ADM-05 the administrative client can be replaced by another one")]
    public async Task ReplaceAdminClient()
    {
        var original = await ReadAdminClientAsync();
        await _admin.PostForAsync<CreatedClientResponse>(
            $"/api/admin/applications/{_keyGate.Id}/clients", ClientDefinitions.Spa("panel"));

        var response = await _admin.PostAsync($"/api/admin/clients/{original.Id}/deactivate", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Theory(DisplayName = "ADM-09 a still valid token of a deactivated or demoted administrator gets 403")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefuseStaleAdmin(bool demote)
    {
        await AddSecondAdminAsync();
        var second = _factory.CreateApiClient(await _factory.SignInAsAdminAsync(Second));
        var before = (await second.GetAsync("/api/admin/users")).StatusCode;

        var user = (await _admin.GetFromJsonAsync<PagedResult<UserResponse>>("/api/admin/users"))!
            .Items.Single(candidate => candidate.Email == Second);
        if (demote)
        {
            await _admin.DeleteAsync(RoleUrl(user.Id));
        }
        else
        {
            await DeactivateAsync(user.Id);
        }

        Assert.Equal(HttpStatusCode.OK, before);
        Assert.Equal(HttpStatusCode.Forbidden, (await second.GetAsync("/api/admin/users")).StatusCode);
    }
}
