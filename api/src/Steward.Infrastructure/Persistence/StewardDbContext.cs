using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Steward.Application.Common.Exceptions;
using Steward.Application.Common.Interfaces;
using Steward.Domain.Households;

namespace Steward.Infrastructure.Persistence;

public sealed class StewardDbContext(
    DbContextOptions<StewardDbContext> options)
    : IdentityUserContext<User, Guid>(options),
      IUnitOfWork,
      IDataProtectionKeyContext
{
    public DbSet<Household> Households => Set<Household>();

    public DbSet<HouseholdMember> HouseholdMembers =>
        Set<HouseholdMember>();

    public DbSet<DataProtectionKey> DataProtectionKeys
    {
        get;
        set;
    } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(StewardDbContext).Assembly);
    }

    async Task<int> IUnitOfWork.SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyException(
                "The persisted data was modified by another operation.",
                exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                TableName: "household_members",
                ConstraintName: "IX_household_members_household_id_user_id"
            })
        {
            throw new ConcurrencyException(
                "The household membership already exists.",
                exception);
        }
    }
}
