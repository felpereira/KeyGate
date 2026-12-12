using System.Net.Http.Json;
using KeyGate.Core.Dtos;

namespace KeyGate.Tests.Integration;

/// <summary>Creates records through the administrative API.</summary>
internal static class AdminApi
{
    public const string TemporaryPassword = "a temporary password";

    public static async Task<T> PostForAsync<T>(this HttpClient admin, string url, object body)
    {
        var response = await admin.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public static Task<ApplicationResponse> AddApplicationAsync(this HttpClient admin, string key) =>
        admin.PostForAsync<ApplicationResponse>("/api/admin/applications", new CreateApplicationRequest(key, key));

    public static Task<RoleResponse> AddRoleAsync(this HttpClient admin, Guid applicationId, string name) =>
        admin.PostForAsync<RoleResponse>($"/api/admin/applications/{applicationId}/roles", new CreateRoleRequest(name));

    public static Task<UserResponse> AddUserAsync(this HttpClient admin, string email) =>
        admin.PostForAsync<UserResponse>(
            "/api/admin/users", new CreateUserRequest(email, "New User", TemporaryPassword));
}
