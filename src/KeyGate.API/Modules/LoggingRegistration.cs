namespace KeyGate.API.Modules;

public static class LoggingRegistration
{
    // These write tokens, codes, cookies or query strings below Warning.
    private static readonly string[] SensitiveCategories =
    [
        "Microsoft.AspNetCore.Hosting.Diagnostics",
        // Logs redirect destinations, which carry ID token hints, and action arguments.
        "Microsoft.AspNetCore.Mvc",
        "Microsoft.EntityFrameworkCore.Database.Command",
        "OpenIddict"
    ];

    /// <summary>Holds the sensitive categories at Warning whatever the configuration asks for.</summary>
    public static IServiceCollection PinSensitiveLogLevels(this IServiceCollection services) =>
        services.PostConfigure<LoggerFilterOptions>(options =>
        {
            foreach (var rule in options.Rules.Where(IsSensitive).ToList())
            {
                options.Rules.Remove(rule);
            }

            // A rule naming a provider beats one that does not, so each configured provider gets its own.
            var providers = options.Rules.Select(rule => rule.ProviderName).Append(null).Distinct().ToList();
            foreach (var provider in providers)
            {
                foreach (var category in SensitiveCategories)
                {
                    options.Rules.Add(new LoggerFilterRule(provider, category, LogLevel.Warning, null));
                }
            }
        });

    private static bool IsSensitive(LoggerFilterRule rule) =>
        SensitiveCategories.Any(category =>
            rule.CategoryName?.StartsWith(category, StringComparison.OrdinalIgnoreCase) == true);
}
