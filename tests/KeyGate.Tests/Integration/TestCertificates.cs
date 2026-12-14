using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace KeyGate.Tests.Integration;

/// <summary>Self-signed certificates written to temporary files, as an operator would provide them.</summary>
internal static class TestCertificates
{
    public const string Password = "test-only-password";

    private static readonly Lazy<(string Signing, string Encryption, string DataProtection)> Files = new(() => (
        Write(X509KeyUsageFlags.DigitalSignature),
        Write(X509KeyUsageFlags.KeyEncipherment),
        Write(X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.DataEncipherment)));

    public static string Signing => Files.Value.Signing;

    public static string Encryption => Files.Value.Encryption;

    public static string DataProtection => Files.Value.DataProtection;

    private static string Write(X509KeyUsageFlags usage)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=KeyGate Test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(usage, critical: true));
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        var path = Path.Combine(Path.GetTempPath(), $"keygate-test-{Guid.NewGuid():N}.pfx");
        File.WriteAllBytes(path, certificate.Export(X509ContentType.Pkcs12, Password));
        return path;
    }
}
