using Microsoft.EntityFrameworkCore;
using Steward.Application.Common.Interfaces;
using Steward.Domain.Households;

namespace Steward.Infrastructure.Persistence;

public sealed class StewardDbContext(
    DbContextOptions<StewardDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Household> Households => Set<Household>();

    public DbSet<HouseholdMember> HouseholdMembers =>
        Set<HouseholdMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(StewardDbContext).Assembly);
    }
}
