using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Steward.Infrastructure.Persistence;

namespace Steward.Api.Persistence;

public sealed class StewardDbContextFactory
    : IDesignTimeDbContextFactory<StewardDbContext>
{
    public StewardDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration
            .GetConnectionString("DefaultConnection");

        var options = new DbContextOptionsBuilder<StewardDbContext>();

        options.UseNpgsql(connectionString);
        options.UseOpenIddict();

        return new StewardDbContext(options.Options);
    }
}
