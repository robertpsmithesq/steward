using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Steward.Infrastructure.Persistence;

namespace Steward.Api.Authentication;

public static class DataProtectionExtensions
{
    public static IServiceCollection AddStewardDataProtection(
        this IServiceCollection services,
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        if (environment.IsDevelopment() ||
            environment.IsEnvironment("Testing"))
        {
            return services;
        }

        var certificate = ProductionCertificateLoader.Load(
            configuration,
            "Authentication:DataProtection",
            X509KeyUsageFlags.KeyEncipherment);

        services.AddDataProtection()
            .SetApplicationName("Steward")
            .PersistKeysToDbContext<StewardDbContext>()
            .ProtectKeysWithCertificate(certificate);

        return services;
    }
}
