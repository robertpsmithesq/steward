using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Steward.Infrastructure.Persistence;
using Steward.Infrastructure.Tests.Fixtures;

namespace Steward.Infrastructure.Tests.Persistence;

[Collection(PostgreSqlCollection.Name)]
public sealed class DataProtectionPersistenceTests(
    PostgreSqlFixture fixture)
{
    [Fact]
    public async Task ProtectedData_SurvivesServiceProviderRecreation()
    {
        await ResetKeysAsync();

        using var certificate = CreateCertificate();

        var applicationName = Guid.NewGuid().ToString();
        const string payload = "steward-protected-data";

        string protectedPayload;

        await using (var provider = CreateProvider(
            certificate,
            applicationName))
        {
            var protector = CreateProtector(provider);

            protectedPayload = protector.Protect(payload);

            Assert.NotEqual(payload, protectedPayload);
        }

        await using (var provider = CreateProvider(
            certificate,
            applicationName))
        {
            var protector = CreateProtector(provider);

            Assert.Equal(
                payload,
                protector.Unprotect(protectedPayload));
        }
    }

    [Fact]
    public async Task PersistedKeys_ContainEncryptedKeyMaterial()
    {
        await ResetKeysAsync();

        using var certificate = CreateCertificate();

        await using var provider = CreateProvider(
            certificate,
            Guid.NewGuid().ToString());

        CreateProtector(provider).Protect("test-payload");

        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var keys = await context.DataProtectionKeys
            .AsNoTracking()
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.NotEmpty(keys);

        Assert.All(keys, key =>
        {
            Assert.NotNull(key.Xml);

            var xml = XElement.Parse(key.Xml);

            Assert.Contains(
                xml.Descendants(),
                element => element.Name.LocalName == "encryptedSecret");

            Assert.DoesNotContain(
                xml.Descendants(),
                element => element.Name.LocalName == "masterKey");
        });
    }

    [Fact]
    public async Task ProtectedData_WithDifferentCertificate_CannotBeUnprotected()
    {
        await ResetKeysAsync();

        using var originalCertificate = CreateCertificate();
        using var differentCertificate = CreateCertificate();

        var applicationName = Guid.NewGuid().ToString();

        string protectedPayload;

        await using (var provider = CreateProvider(
            originalCertificate,
            applicationName))
        {
            protectedPayload = CreateProtector(provider)
                .Protect("steward-protected-data");
        }

        await using (var provider = CreateProvider(
            differentCertificate,
            applicationName))
        {
            var protector = CreateProtector(provider);

            Assert.ThrowsAny<CryptographicException>(() =>
                protector.Unprotect(protectedPayload));
        }
    }

    private async Task ResetKeysAsync()
    {
        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        await context.DataProtectionKeys.ExecuteDeleteAsync(
            TestContext.Current.CancellationToken);
    }

    private ServiceProvider CreateProvider(
        X509Certificate2 certificate,
        string applicationName)
    {
        var services = new ServiceCollection();

        services.AddLogging();

        services.AddInfrastructure(fixture.ConnectionString);

        services.AddDataProtection()
            .SetApplicationName(applicationName)
            .PersistKeysToDbContext<StewardDbContext>()
            .ProtectKeysWithCertificate(certificate);

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
    }

    private static IDataProtector CreateProtector(
        IServiceProvider provider)
    {
        return provider
            .GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("Steward.IntegrationTests");
    }

    private static X509Certificate2 CreateCertificate()
    {
        using var rsa = RSA.Create(2048);

        var request = new CertificateRequest(
            "CN=Steward Data Protection Test",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        request.CertificateExtensions.Add(
            new X509KeyUsageExtension(
                X509KeyUsageFlags.KeyEncipherment,
                critical: true));

        return request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(1));
    }
}
