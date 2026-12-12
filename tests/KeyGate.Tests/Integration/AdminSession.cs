using System.Net.Http.Headers;
using KeyGate.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

/// <summary>Signs the seeded administrator in through the real flow and calls the API with the token.</summary>
internal static class AdminSession
{
    public static async Task<string> SignInAsAdminAsync(
        this KeyGateFactory factory, string email = KeyGateFactory.AdminEmail)
    {
        // The temporary password is replaced by its own flow (LOGIN-07); here it is just cleared.
        await factory.ExecuteScopeAsync(async provider =>
        {
            var users = provider.GetRequiredService<UserManager<KeyGateUser>>();
            var user = (await users.FindByEmailAsync(email))!;
            user.MustChangePassword = false;
            await users.UpdateAsync(user);
        });
        var tokens = await OAuthDriver.SignInForTokensAsync(
            factory.CreateBrowser(), KeyGateFactory.AdminClientId, email, "openid offline_access");
        return tokens.AccessToken;
    }

    public static HttpClient CreateApiClient(this KeyGateFactory factory, string token)
    {
        var client = factory.CreateBrowser();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<HttpClient> CreateAdminClientAsync(this KeyGateFactory factory) =>
        factory.CreateApiClient(await factory.SignInAsAdminAsync());
}
