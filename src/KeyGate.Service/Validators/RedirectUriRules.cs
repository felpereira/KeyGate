using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Service.Validators;

/// <summary>Which redirect URIs a client may register, whether through the API or the first-admin seed.</summary>
internal static class RedirectUriRules
{
    // Schemes a browser executes or reads locally instead of handing to an application.
    private static readonly string[] ForbiddenSchemes = ["javascript", "data", "file", "vbscript"];

    public static bool IsAcceptable(string? value, string? applicationType)
    {
        // "/path" parses as a file URI on some systems, so the scheme has to be written out.
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || !value.StartsWith(uri.Scheme + ':', StringComparison.OrdinalIgnoreCase)
            || value.Contains('#'))
        {
            return false;
        }

        if (uri.Scheme == Uri.UriSchemeHttps)
        {
            return true;
        }

        return uri.Scheme == Uri.UriSchemeHttp
            ? uri.IsLoopback
            : applicationType == ApplicationTypes.Native && !ForbiddenSchemes.Contains(uri.Scheme);
    }
}
