using System.Security.Cryptography.X509Certificates;
using KeyGate.Core.Settings;

namespace KeyGate.API.Modules;

internal static class CertificateFiles
{
    public static X509Certificate2 ReadCertificate(this CertificateFile file) =>
        X509CertificateLoader.LoadPkcs12FromFile(file.Path, file.Password);
}
