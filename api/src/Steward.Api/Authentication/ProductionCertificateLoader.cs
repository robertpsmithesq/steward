using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Steward.Api.Authentication;

internal static class ProductionCertificateLoader
{
    public static X509Certificate2 Load(
        IConfiguration configuration,
        string sectionName,
        X509KeyUsageFlags requiredUsage)
    {
        var section = configuration.GetSection(sectionName);

        var encodedCertificate = section["Certificate"];
        var password = section["Password"];

        if (string.IsNullOrWhiteSpace(encodedCertificate) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                $"Certificate configuration '{sectionName}' is required.");
        }

        var certificateBytes = Convert.FromBase64String(
            encodedCertificate);

        X509Certificate2 certificate;

        try
        {
            // macOS requires a temporary keychain for PFX imports.
            var storageFlags = OperatingSystem.IsMacOS()
                ? X509KeyStorageFlags.DefaultKeySet
                : X509KeyStorageFlags.EphemeralKeySet;

            certificate = X509CertificateLoader.LoadPkcs12(
                certificateBytes,
                password,
                storageFlags);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(certificateBytes);
        }

        using var privateKey = certificate.GetRSAPrivateKey();

        if (privateKey is null || privateKey.KeySize < 2048)
        {
            certificate.Dispose();

            throw new InvalidOperationException(
                $"Certificate '{sectionName}' requires an RSA private key of at least 2048 bits.");
        }

        var now = DateTime.UtcNow;

        if (certificate.NotBefore.ToUniversalTime() > now ||
            certificate.NotAfter.ToUniversalTime() <= now)
        {
            certificate.Dispose();

            throw new InvalidOperationException(
                $"Certificate '{sectionName}' is not currently valid.");
        }

        var keyUsage = certificate.Extensions
            .OfType<X509KeyUsageExtension>()
            .SingleOrDefault();

        if (keyUsage is null ||
            (keyUsage.KeyUsages & requiredUsage) != requiredUsage)
        {
            certificate.Dispose();

            throw new InvalidOperationException(
                $"Certificate '{sectionName}' does not support the required key usage.");
        }

        return certificate;
    }
}
