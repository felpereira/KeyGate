using KeyGate.Core.Entities;
using KeyGate.Core.Settings;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.API.Modules;

public static class IdentityRegistration
{
    public static IServiceCollection AddKeyGateIdentity(this IServiceCollection services, KeyGateOptions settings)
    {
        services.AddIdentityCore<KeyGateUser>(options => ConfigureAccounts(options, settings))
            .AddSignInManager()
            .AddKeyGateStores();

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, options => ConfigureSession(options, settings));
        services.AddScoped<ISecurityStampValidator, SecurityStampValidator<KeyGateUser>>();
        // Checked on every request, so a reset or a deactivation ends the session at once.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<TimeProvider>((options, time) => options.TimeProvider = time);
        services.AddOptions<SecurityStampValidatorOptions>()
            .Configure<TimeProvider>((options, time) => options.TimeProvider = time);

        return services;
    }

    private static void ConfigureAccounts(IdentityOptions options, KeyGateOptions settings)
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = settings.MinimumPasswordLength;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
        options.Lockout.MaxFailedAccessAttempts = settings.MaxFailedSignInAttempts;
        options.Lockout.DefaultLockoutTimeSpan = settings.LockoutDuration;
    }

    private static void ConfigureSession(CookieAuthenticationOptions options, KeyGateOptions settings)
    {
        options.Cookie.Name = "keygate.session";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = settings.SessionLifetime;
        options.SlidingExpiration = true;
        options.LoginPath = "/account/login";
        options.ReturnUrlParameter = "returnUrl";
        options.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;
    }
}
