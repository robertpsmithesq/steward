using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Steward.Application.Common.Interfaces;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;
using Steward.Infrastructure.Persistence;
using Steward.Infrastructure.Tests.Fixtures;

namespace Steward.Infrastructure.Tests.Persistence.Households;

[Collection(PostgreSqlCollection.Name)]
public sealed class HouseholdConstraintTests(
    PostgreSqlFixture fixture)
{
    [Fact]
    public async Task InsertMembership_DuplicateMembership_ViolatesUniqueConstraint()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var household = await CreateHouseholdAsync();
        var owner = Assert.Single(household.Members);

        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO household_members
                    (id, household_id, user_id, role, created_at)
                VALUES
                    ({Guid.CreateVersion7()},
                     {household.Id},
                     {owner.UserId},
                     {(int)HouseholdRole.Member},
                     {DateTimeOffset.UtcNow})
                """,
                cancellationToken));

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            exception.SqlState);
    }

    [Fact]
    public async Task InsertMembership_UnknownUser_ViolatesForeignKey()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var household = await CreateHouseholdAsync();

        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO household_members
                    (id, household_id, user_id, role, created_at)
                VALUES
                    ({Guid.CreateVersion7()},
                     {household.Id},
                     {Guid.CreateVersion7()},
                     {(int)HouseholdRole.Member},
                     {DateTimeOffset.UtcNow})
                """,
                cancellationToken));

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            exception.SqlState);
    }

    [Fact]
    public async Task InsertMembership_UnknownHousehold_ViolatesForeignKey()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var user = await CreateUserAsync();

        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO household_members
                    (id, household_id, user_id, role, created_at)
                VALUES
                    ({Guid.CreateVersion7()},
                     {Guid.CreateVersion7()},
                     {user.Id},
                     {(int)HouseholdRole.Member},
                     {DateTimeOffset.UtcNow})
                """,
                cancellationToken));

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            exception.SqlState);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public async Task UpdateMembership_InvalidRole_ViolatesCheckConstraint(
        int role)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var household = await CreateHouseholdAsync();
        var membership = Assert.Single(household.Members);

        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                UPDATE household_members
                SET role = {role}
                WHERE id = {membership.Id}
                """,
                cancellationToken));

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            exception.SqlState);
    }

    [Fact]
    public async Task DeleteUser_ExistingMembership_ViolatesDeleteRestriction()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var household = await CreateHouseholdAsync();
        var owner = Assert.Single(household.Members);

        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DELETE FROM users
                WHERE id = {owner.UserId}
                """,
                cancellationToken));

        Assert.Equal(
            PostgresErrorCodes.RestrictViolation,
            exception.SqlState);
    }

    [Fact]
    public async Task UpdateHousehold_NameTooLong_ViolatesColumnConstraint()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var household = await CreateHouseholdAsync();

        var name = new string('a', Household.MaxNameLength + 1);

        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                UPDATE households
                SET name = {name}
                WHERE id = {household.Id}
                """,
                cancellationToken));

        Assert.Equal(
            PostgresErrorCodes.StringDataRightTruncation,
            exception.SqlState);
    }

    [Fact]
    public async Task UpdateUser_DuplicateNormalizedEmail_ViolatesUniqueConstraint()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var firstUser = await CreateUserAsync();
        var secondUser = await CreateUserAsync();

        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                UPDATE users
                SET normalized_email = {firstUser.NormalizedEmail}
                WHERE id = {secondUser.Id}
                """,
                cancellationToken));

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            exception.SqlState);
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

    private async Task<Household> CreateHouseholdAsync()
    {
        var owner = await CreateUserAsync();
        var household = new Household("Personal", owner.Id);

        await using var scope = fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        repository.Add(household);

        await unitOfWork.SaveChangesAsync(
            TestContext.Current.CancellationToken);

        return household;
    }
}
