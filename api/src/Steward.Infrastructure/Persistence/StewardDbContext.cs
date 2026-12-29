using Microsoft.EntityFrameworkCore;

namespace Steward.Infrastructure.Persistence;

public sealed class StewardDbContext(
    DbContextOptions<StewardDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(StewardDbContext).Assembly);
    }
}
