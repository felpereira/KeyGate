using KeyGate.Core.Settings;
using KeyGate.Repository;
using Microsoft.AspNetCore.DataProtection;

namespace KeyGate.API.Modules;

public static class DataProtectionRegistration
{
    /// <summary>
    /// Cookie and antiforgery keys live in the database, so every instance reads them, encrypted with the first
    /// certificate. Older certificates stay listed until the keys they protect expire.
    /// </summary>
    public static IServiceCollection AddKeyGateDataProtection(
        this IServiceCollection services, KeyGateOptions settings)
    {
        var builder = services.AddDataProtection()
            .SetApplicationName("KeyGate")
            .PersistKeysToDbContext<KeyGateDbContext>();
        var certificates = settings.Certificates.DataProtection.Select(file => file.ReadCertificate()).ToArray();
        if (certificates.Length > 0)
        {
            builder.ProtectKeysWithCertificate(certificates[0]).UnprotectKeysWithAnyCertificate(certificates);
        }

        return services;
    }
}
