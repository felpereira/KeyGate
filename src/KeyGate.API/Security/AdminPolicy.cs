using System.Security.Claims;
using KeyGate.Core.Entities;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Authorization;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.API.Security;

/// <summary>A bearer token for KeyGate, with the admin role, whose user is still an active administrator.</summary>
public static class AdminPolicy
{
    public const string Name = "KeyGateAdmin";

    public static IServiceCollection AddAdminPolicy(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder().AddPolicy(Name, policy => policy
            // Bearer only: the session cookie must never authorize the administrative API.
            .AddAuthenticationSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)
            .RequireAuthenticatedUser()
            .RequireAssertion(context => context.User.GetAudiences().Contains(Application.ReservedKey)
                && context.User.HasClaim(Claims.Role, Application.AdminRoleName))
            .AddRequirements(new ActiveAdminRequirement()));
        services.AddScoped<IAuthorizationHandler, ActiveAdminHandler>();
        return services;
    }

    public static Guid? FindUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(Claims.Subject), out var id) ? id : null;
}

public sealed class ActiveAdminRequirement : IAuthorizationRequirement;

/// <summary>The token outlives a deactivation or demotion, so the database decides.</summary>
public class ActiveAdminHandler(IAdminDirectory admins, IHttpContextAccessor accessor)
    : AuthorizationHandler<ActiveAdminRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, ActiveAdminRequirement requirement)
    {
        var cancellationToken = accessor.HttpContext?.RequestAborted ?? CancellationToken.None;
        if (context.User.FindUserId() is { } userId && await admins.IsActiveAdminAsync(userId, cancellationToken))
        {
            context.Succeed(requirement);
        }
    }
}
