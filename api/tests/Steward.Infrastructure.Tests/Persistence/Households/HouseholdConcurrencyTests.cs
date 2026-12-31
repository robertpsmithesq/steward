using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Steward.Application.Common.Exceptions;
using Steward.Application.Common.Interfaces;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;
using Steward.Infrastructure.Persistence;
using Steward.Infrastructure.Tests.Fixtures;

namespace Steward.Infrastructure.Tests.Persistence.Households;

[Collection(PostgreSqlCollection.Name)]
public sealed class HouseholdConcurrencyTests(
    PostgreSqlFixture fixture)
{
    [Fact]
    public async Task Rename_ConcurrentUpdates_RejectsStaleUpdate()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var owner = await CreateUserAsync();
        var household = new Household("Personal", owner.Id);

        await PersistHouseholdAsync(household);

        await using var firstScope = fixture.CreateScope();
        await using var secondScope = fixture.CreateScope();

        var first = await LoadHouseholdAsync(
            firstScope, household.Id);

        var second = await LoadHouseholdAsync(
            secondScope, household.Id);

        Assert.Equal(first.Version, second.Version);

        first.Rename("First Update");
        second.Rename("Second Update");

        await GetUnitOfWork(firstScope)
            .SaveChangesAsync(cancellationToken);

        var exception = await Assert.ThrowsAsync<ConcurrencyException>(
            () => GetUnitOfWork(secondScope)
                .SaveChangesAsync(cancellationToken));

        Assert.IsType<DbUpdateConcurrencyException>(
            exception.InnerException);

        var persisted = await ReadPersistedHouseholdAsync(
            household.Id);

        Assert.Equal("First Update", persisted.Name);
        Assert.Equal(2L, persisted.Version);
    }

    [Fact]
    public async Task RemoveMember_ConcurrentOwnerRemovals_PreservesOwner()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var firstOwner = await CreateUserAsync();
        var secondOwner = await CreateUserAsync();

        var household = new Household("Personal", firstOwner.Id);
        household.AddMember(secondOwner.Id, HouseholdRole.Owner);

        await PersistHouseholdAsync(household);

        await using var firstScope = fixture.CreateScope();
        await using var secondScope = fixture.CreateScope();

        var first = await LoadHouseholdAsync(
            firstScope, household.Id);

        var second = await LoadHouseholdAsync(
            secondScope, household.Id);

        Assert.Equal(first.Version, second.Version);

        first.RemoveMember(secondOwner.Id);
        second.RemoveMember(firstOwner.Id);

        await GetUnitOfWork(firstScope)
            .SaveChangesAsync(cancellationToken);

        await Assert.ThrowsAsync<ConcurrencyException>(
            () => GetUnitOfWork(secondScope)
                .SaveChangesAsync(cancellationToken));

        var persisted = await ReadPersistedHouseholdAsync(
            household.Id);

        var remainingMember = Assert.Single(persisted.Members);

        Assert.Equal(firstOwner.Id, remainingMember.UserId);
        Assert.Equal(HouseholdRole.Owner, remainingMember.Role);
        Assert.Equal(3L, persisted.Version);
    }

    [Fact]
    public async Task ChangeMemberRole_ConcurrentDemotions_PreservesOwner()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var firstOwner = await CreateUserAsync();
        var secondOwner = await CreateUserAsync();

        var household = new Household("Personal", firstOwner.Id);
        household.AddMember(secondOwner.Id, HouseholdRole.Owner);

        await PersistHouseholdAsync(household);

        await using var firstScope = fixture.CreateScope();
        await using var secondScope = fixture.CreateScope();

        var first = await LoadHouseholdAsync(
            firstScope, household.Id);

        var second = await LoadHouseholdAsync(
            secondScope, household.Id);

        first.ChangeMemberRole(
            secondOwner.Id, HouseholdRole.Member);

        second.ChangeMemberRole(
            firstOwner.Id, HouseholdRole.Member);

        await GetUnitOfWork(firstScope)
            .SaveChangesAsync(cancellationToken);

        await Assert.ThrowsAsync<ConcurrencyException>(
            () => GetUnitOfWork(secondScope)
                .SaveChangesAsync(cancellationToken));

        var persisted = await ReadPersistedHouseholdAsync(
            household.Id);

        Assert.Equal(2, persisted.Members.Count);

        var remainingOwner = Assert.Single(persisted.Members, member => member.Role == HouseholdRole.Owner);

        Assert.Equal(firstOwner.Id, remainingOwner.UserId);
        Assert.Equal(3L, persisted.Version);
    }

    [Fact]
    public async Task SaveChanges_ConcurrentConflict_DoesNotPersistPartialChanges()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var owner = await CreateUserAsync();
        var newMember = await CreateUserAsync();
        var existingMember = await CreateUserAsync();

        var household = new Household("Personal", owner.Id);

        household.AddMember(
            existingMember.Id, HouseholdRole.Member);

        await PersistHouseholdAsync(household);

        await using var firstScope = fixture.CreateScope();
        await using var secondScope = fixture.CreateScope();

        var first = await LoadHouseholdAsync(
            firstScope, household.Id);

        var second = await LoadHouseholdAsync(
            secondScope, household.Id);

        first.Rename("Committed Name");

        second.Rename("Rejected Name");

        second.AddMember(
            newMember.Id, HouseholdRole.Member);

        second.RemoveMember(existingMember.Id);

        await GetUnitOfWork(firstScope)
            .SaveChangesAsync(cancellationToken);

        await Assert.ThrowsAsync<ConcurrencyException>(
            () => GetUnitOfWork(secondScope)
                .SaveChangesAsync(cancellationToken));

        var persisted = await ReadPersistedHouseholdAsync(
            household.Id);

        Assert.Equal("Committed Name", persisted.Name);
        Assert.Equal(3L, persisted.Version);
        Assert.Equal(2, persisted.Members.Count);

        Assert.Contains(persisted.Members, member =>
            member.UserId == owner.Id &&
            member.Role == HouseholdRole.Owner);

        Assert.Contains(persisted.Members, member =>
            member.UserId == existingMember.Id);

        Assert.DoesNotContain(persisted.Members, member =>
            member.UserId == newMember.Id);
    }

    [Fact]
    public async Task AddMember_ConcurrentDuplicateAdditions_PersistsSingleMembership()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var owner = await CreateUserAsync();
        var targetUser = await CreateUserAsync();

        var household = new Household("Personal", owner.Id);

        await PersistHouseholdAsync(household);

        await using var firstScope = fixture.CreateScope();
        await using var secondScope = fixture.CreateScope();

        var first = await LoadHouseholdAsync(
            firstScope, household.Id);

        var second = await LoadHouseholdAsync(
            secondScope, household.Id);

        first.AddMember(targetUser.Id, HouseholdRole.Member);
        second.AddMember(targetUser.Id, HouseholdRole.Member);

        await GetUnitOfWork(firstScope)
            .SaveChangesAsync(cancellationToken);

        await Assert.ThrowsAsync<ConcurrencyException>(
            () => GetUnitOfWork(secondScope)
                .SaveChangesAsync(cancellationToken));

        var persisted = await ReadPersistedHouseholdAsync(
            household.Id);

        Assert.Equal(2, persisted.Members.Count);
        Assert.Equal(2L, persisted.Version);

        Assert.Single(persisted.Members, member => member.UserId == targetUser.Id);
    }

    [Fact]
    public async Task SaveChanges_DuplicateMembership_TranslatesUniqueViolation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var owner = await CreateUserAsync();
        var targetUser = await CreateUserAsync();

        var household = new Household("Personal", owner.Id);

        await PersistHouseholdAsync(household);

        await using var scope = fixture.CreateScope();

        var existing = await LoadHouseholdAsync(
            scope, household.Id);

        existing.AddMember(targetUser.Id, HouseholdRole.Member);

        // Simulate a conflicting membership insert without
        // incrementing the aggregate version.
        await using (var competingScope = fixture.CreateScope())
        {
            var context = competingScope.ServiceProvider
                .GetRequiredService<StewardDbContext>();

            await context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO household_members
                    (id, household_id, user_id, role, created_at)
                VALUES
                    ({Guid.CreateVersion7()},
                    {household.Id},
                    {targetUser.Id},
                    {(int)HouseholdRole.Member},
                    {DateTimeOffset.UtcNow})
                """,
                cancellationToken);
        }

        var exception = await Assert.ThrowsAsync<ConcurrencyException>(
            () => GetUnitOfWork(scope)
                .SaveChangesAsync(cancellationToken));

        var updateException = Assert.IsType<DbUpdateException>(
            exception.InnerException);

        var postgresException = Assert.IsType<PostgresException>(
            updateException.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgresException.SqlState);

        var persisted = await ReadPersistedHouseholdAsync(
            household.Id);

        Assert.Equal(1L, persisted.Version);
        Assert.Equal(2, persisted.Members.Count);

        Assert.Single(persisted.Members, member => member.UserId == targetUser.Id);
    }

    private async Task<User> CreateUserAsync()
    {
        await using var scope = fixture.CreateScope();

        var identityService = scope.ServiceProvider
            .GetRequiredService<IUserIdentityService>();

        var user = new User(
            $"{Guid.CreateVersion7()}@steward.test",
            "Integration User");

        var errors = await identityService.CreateAsync(
            user,
            "IntegrationTest123!",
            TestContext.Current.CancellationToken);

        Assert.Empty(errors);

        return user;
    }

    private async Task PersistHouseholdAsync(Household household)
    {
        await using var scope = fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        repository.Add(household);

        await GetUnitOfWork(scope).SaveChangesAsync(
            TestContext.Current.CancellationToken);
    }

    private static async Task<Household> LoadHouseholdAsync(
        AsyncServiceScope scope,
        Guid householdId)
    {
        var repository = scope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var household = await repository.GetByIdAsync(
            householdId,
            TestContext.Current.CancellationToken);

        Assert.NotNull(household);

        return household;
    }

    private async Task<Household> ReadPersistedHouseholdAsync(
        Guid householdId)
    {
        await using var scope = fixture.CreateScope();

        return await LoadHouseholdAsync(scope, householdId);
    }

    private static IUnitOfWork GetUnitOfWork(
        AsyncServiceScope scope)
    {
        return scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();
    }
}
