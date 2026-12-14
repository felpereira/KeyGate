using System.Globalization;
using Microsoft.AspNetCore.Authentication;

namespace KeyGate.API.Controllers.Connect;

/// <summary>Data of the sign-in session, kept in the cookie's properties so a principal refresh keeps it.</summary>
public static class SessionProperties
{
    private const string AuthenticationTimeKey = "keygate.auth_time";

    public static AuthenticationProperties CreateProperties(DateTimeOffset authenticationTime) =>
        new(new Dictionary<string, string?>
        {
            [AuthenticationTimeKey] = authenticationTime.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)
        });

    public static DateTimeOffset GetAuthenticationTime(AuthenticationProperties properties) =>
        ParseUnixTime(properties.Items[AuthenticationTimeKey]!);

    public static DateTimeOffset ParseUnixTime(string seconds) =>
        DateTimeOffset.FromUnixTimeSeconds(long.Parse(seconds, CultureInfo.InvariantCulture));
}
