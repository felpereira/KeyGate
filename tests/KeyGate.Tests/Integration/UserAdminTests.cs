using System.Net;
using System.Net.Http.Json;
using KeyGate.Core.Dtos;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Service;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

public sealed class UserAdminTests : IAsyncLifetime
{
    private const string Temporary = "a temporary password";
    private readonly KeyGateFactory _factory = new();
    private HttpClient _admin = null!;

    public async ValueTask InitializeAsync() => _admin = await _factory.CreateAdminClientAsync();

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<HttpResponseMessage> CreateAsync(string? email, string? name = "New User", string? password = Temporary) =>
        _admin.PostAsJsonAsync("/api/admin/users", new CreateUserRequest(email, name, password));

    private async Task<UserResponse> CreateUserAsync(string email) =>
        (await (await CreateAsync(email)).Content.ReadFromJsonAsync<UserResponse>())!;

    private Task<HttpResponseMessage> UpdateAsync(Guid id, string email, string name) =>
        _admin.PutAsJsonAsync($"/api/admin/users/{id}", new UpdateUserRequest(email, name));

    [Theory(DisplayName = "USER-01 a well-formed e-mail with other characters is accepted and signs in")]
    [InlineData("o'connor@example.com")]
    [InlineData("jo\u00e3o@example.com")]
    [InlineData("maria#1@example.com")]
    public async Task AcceptUnusualEmail(string email)
    {
        var response = await CreateAsync(email);
        var signedIn = await OAuthDriver.SignInAsync(
            _factory.CreateBrowser(), "/account/login", email, Temporary);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);
    }

    // A browser refuses to send a field of type "email" with an accent before the "@"; a test client does not.
    [Fact(DisplayName = "USER-01 the sign-in page lets a browser send any e-mail the service accepts")]
    public async Task LeaveEmailCheckToTheService()
    {
        var page = await _factory.CreateBrowser().GetStringAsync("/account/login");

        Assert.DoesNotContain("type=\"email\"", page, StringComparison.Ordinal);
        Assert.Contains("inputmode=\"email\"", page, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "USER-03 an e-mail with spaces or line breaks answers 400")]
    [InlineData("two words@example.com")]
    [InlineData("new@example.com\n")]
    public async Task RefuseEmailWithSpaces(string email)
    {
        var response = await CreateAsync(email);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "USER-02 an e-mail that differs only in case answers 409")]
    public async Task RefuseDuplicateEmail()
    {
        await CreateUserAsync("new@example.com");

        var response = await CreateAsync("NEW@Example.com");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact(DisplayName = "USER-02 a creation that loses the race for the e-mail is a conflict")]
    public async Task RefuseRacingDuplicate()
    {
        await using var loser = _factory.Services.CreateAsyncScope();
        var unitOfWork = new RacingUnitOfWork(
            loser.ServiceProvider.GetRequiredService<IUnitOfWork>(), () => CreateUserAsync("race@example.com"));
        var service = ActivatorUtilities.CreateInstance<UserService>(loser.ServiceProvider, unitOfWork);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateUserAsync(
            new CreateUserRequest("race@example.com", "Second", Temporary), default));
    }

    [Theory(DisplayName = "USER-03 an invalid field answers 400 naming it")]
    [InlineData("not-an-email", "Name", Temporary, "Email")]
    [InlineData("new@example.com", "", Temporary, "DisplayName")]
    [InlineData("new@example.com", "Name", "elevenchars", "TemporaryPassword")]
    public async Task RefuseInvalidField(string email, string name, string password, string field)
    {
        var response = await CreateAsync(email, name, password);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains($"\"{field}\"", body, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "USER-03 a name above 200 characters answers 400")]
    public async Task RefuseLongName()
    {
        var response = await CreateAsync("new@example.com", new string('a', 201));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "USER-05 users are listed in pages and detailed with their roles by application")]
    public async Task ListAndDetailUsers()
    {
        var sales = await _factory.CreateApplicationAsync("sales");
        var user = await _factory.CreateUserAsync("ana@example.com");
        await _factory.AssignRoleAsync(sales, user, "manager");

        var page = await _admin.GetFromJsonAsync<PagedResult<UserResponse>>("/api/admin/users");
        var body = await _admin.GetStringAsync($"/api/admin/users/{user.Id}");
        var detail = await _admin.GetFromJsonAsync<UserDetailResponse>($"/api/admin/users/{user.Id}");

        Assert.Equal((20, 2), (page!.PageSize, page.TotalCount));
        Assert.Equal(("sales", "manager"), (detail!.Roles.Single().ApplicationKey, detail.Roles.Single().Name));
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.NotFound, (await _admin.GetAsync($"/api/admin/users/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _admin.GetAsync("/api/admin/users?pageSize=101")).StatusCode);
    }

    [Fact(DisplayName = "USER-07 name and e-mail are updated under the same rules")]
    public async Task UpdateUser()
    {
        var user = await CreateUserAsync("new@example.com");
        await CreateUserAsync("taken@example.com");

        var updated = await UpdateAsync(user.Id, "changed@example.com", "Changed Name");
        var stored = await _admin.GetFromJsonAsync<UserDetailResponse>($"/api/admin/users/{user.Id}");

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(("changed@example.com", "Changed Name"), (stored!.Email, stored.DisplayName));
        Assert.Equal(HttpStatusCode.Conflict, (await UpdateAsync(user.Id, "TAKEN@example.com", "x")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UpdateAsync(user.Id, "changed@example.com", "")).StatusCode);
    }
}
