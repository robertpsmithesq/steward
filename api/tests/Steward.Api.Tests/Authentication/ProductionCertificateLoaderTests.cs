using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Configuration;
using Steward.Api.Authentication;

namespace Steward.Api.Tests.Authentication;

public sealed class ProductionCertificateLoaderTests
{
    private const string _section = "Authentication:Signing";
    private const string _password = "test-certificate-password";

    [Theory]
    [InlineData(X509KeyUsageFlags.DigitalSignature)]
    [InlineData(X509KeyUsageFlags.KeyEncipherment)]
    public void Load_WithValidCertificate_ReturnsCertificate(
        X509KeyUsageFlags usage)
    {
        var configuration = CreateConfiguration(
            CreateCertificate(usage));

        using var certificate = ProductionCertificateLoader.Load(
            configuration,
            _section,
            usage);

        Assert.True(certificate.HasPrivateKey);

        using var key = certificate.GetRSAPrivateKey();

        Assert.NotNull(key);
        Assert.Equal(2048, key.KeySize);
    }

    [Fact]
    public void Load_WithoutConfiguration_Throws()
    {
        var configuration = new ConfigurationBuilder().Build();

        Assert.Throws<InvalidOperationException>(() =>
            ProductionCertificateLoader.Load(
                configuration,
                _section,
                X509KeyUsageFlags.DigitalSignature));
    }

    [Fact]
    public void Load_WithInvalidBase64_Throws()
    {
        var configuration = CreateConfiguration("invalid-base64!");

        Assert.Throws<FormatException>(() =>
            ProductionCertificateLoader.Load(
                configuration,
                _section,
                X509KeyUsageFlags.DigitalSignature));
    }

    [Fact]
    public void Load_WithIncorrectPassword_Throws()
    {
        var configuration = CreateConfiguration(
            CreateCertificate(),
            "incorrect-password");

        Assert.ThrowsAny<CryptographicException>(() =>
            ProductionCertificateLoader.Load(
                configuration,
                _section,
                X509KeyUsageFlags.DigitalSignature));
    }

    [Fact]
    public void Load_WithExpiredCertificate_Throws()
    {
        var now = DateTimeOffset.UtcNow;

        var configuration = CreateConfiguration(
            CreateCertificate(
                notBefore: now.AddDays(-10),
                notAfter: now.AddDays(-1)));

        Assert.Throws<InvalidOperationException>(() =>
            ProductionCertificateLoader.Load(
                configuration,
                _section,
                X509KeyUsageFlags.DigitalSignature));
    }

    [Fact]
    public void Load_WithFutureCertificate_Throws()
    {
        var now = DateTimeOffset.UtcNow;

        var configuration = CreateConfiguration(
            CreateCertificate(
                notBefore: now.AddDays(1),
                notAfter: now.AddDays(10)));

        Assert.Throws<InvalidOperationException>(() =>
            ProductionCertificateLoader.Load(
                configuration,
                _section,
                X509KeyUsageFlags.DigitalSignature));
    }

    [Fact]
    public void Load_WithInsufficientKeySize_Throws()
    {
        var configuration = CreateConfiguration(
            CreateCertificate(keySize: 1024));

        Assert.Throws<InvalidOperationException>(() =>
            ProductionCertificateLoader.Load(
                configuration,
                _section,
                X509KeyUsageFlags.DigitalSignature));
    }

    [Fact]
    public void Load_WithIncorrectKeyUsage_Throws()
    {
        var configuration = CreateConfiguration(
            CreateCertificate(X509KeyUsageFlags.KeyEncipherment));

        Assert.Throws<InvalidOperationException>(() =>
            ProductionCertificateLoader.Load(
                configuration,
                _section,
                X509KeyUsageFlags.DigitalSignature));
    }

    [Fact]
    public void Load_WithoutKeyUsageExtension_Throws()
    {
        var configuration = CreateConfiguration(
            CreateCertificate(usage: null));

        Assert.Throws<InvalidOperationException>(() =>
            ProductionCertificateLoader.Load(
                configuration,
                _section,
                X509KeyUsageFlags.DigitalSignature));
    }

    [Fact]
    public void Load_WithoutPrivateKey_Throws()
    {
        var configuration = CreateConfiguration(
            CreateCertificate(includePrivateKey: false));

        Assert.Throws<InvalidOperationException>(() =>
            ProductionCertificateLoader.Load(
                configuration,
                _section,
                X509KeyUsageFlags.DigitalSignature));
    }

    private static IConfiguration CreateConfiguration(
        string certificate,
        string password = _password)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{_section}:Certificate"] = certificate,
                [$"{_section}:Password"] = password
            })
            .Build();
    }

    private static string CreateCertificate(
        X509KeyUsageFlags? usage = X509KeyUsageFlags.DigitalSignature,
        int keySize = 2048,
        DateTimeOffset? notBefore = null,
        DateTimeOffset? notAfter = null,
        bool includePrivateKey = true)
    {
        using var rsa = RSA.Create(keySize);

        var request = new CertificateRequest(
            "CN=Steward Test Certificate",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        if (usage.HasValue)
        {
            request.CertificateExtensions.Add(
                new X509KeyUsageExtension(usage.Value, critical: true));
        }

        using var certificate = request.CreateSelfSigned(
            notBefore ?? DateTimeOffset.UtcNow.AddDays(-1),
            notAfter ?? DateTimeOffset.UtcNow.AddDays(1));

        if (includePrivateKey)
        {
            return Convert.ToBase64String(
                certificate.Export(X509ContentType.Pfx, _password));
        }

        using var publicCertificate =
            X509CertificateLoader.LoadCertificate(
                certificate.RawData);

        return Convert.ToBase64String(
            publicCertificate.Export(X509ContentType.Pfx, _password));
    }
}
