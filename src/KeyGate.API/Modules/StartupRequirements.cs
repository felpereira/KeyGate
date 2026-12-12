using KeyGate.Core.Settings;

namespace KeyGate.API.Modules;

public static class StartupRequirements
{
    /// <summary>
    /// Outside Development the service refuses to start without its own certificates and public address: the
    /// alternative is keys that differ between instances and an issuer taken from whoever asks.
    /// </summary>
    public static void EnsureProductionSettings(this KeyGateOptions settings, bool isDevelopment)
    {
        if (isDevelopment)
        {
            return;
        }

        var missing = new List<string>();
        if (settings.Issuer is not { IsAbsoluteUri: true } issuer || issuer.Scheme != Uri.UriSchemeHttps)
        {
            missing.Add("Issuer (an https address)");
        }

        if (settings.Certificates.Signing.Length == 0)
        {
            missing.Add("Certificates:Signing");
        }

        if (settings.Certificates.Encryption.Length == 0)
        {
            missing.Add("Certificates:Encryption");
        }

        if (settings.Certificates.DataProtection.Length == 0)
        {
            missing.Add("Certificates:DataProtection");
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                "Missing required settings under KeyGate: " + string.Join(", ", missing) + ".");
        }
    }
}
