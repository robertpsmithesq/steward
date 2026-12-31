using Microsoft.Extensions.DependencyInjection;
using Steward.Application.Common.Interfaces;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;
using Steward.Infrastructure.Tests.Fixtures;

namespace Steward.Infrastructure.Tests.Persistence.Households;

[Collection(PostgreSqlCollection.Name)]
public sealed class HouseholdRepositoryTests(
    PostgreSqlFixture fixture)
{
    [Fact]
    public async Task Add_NewHousehold_PersistsAggregateAndOwner()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var owner = await CreateUserAsync();

        var household = new Household("Personal", owner.Id);

        await using (var scope = fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IHouseholdRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            repository.Add(household);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await using var readScope = fixture.CreateScope();

        var readRepository = readScope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var persisted = await readRepository.GetByIdAsync(
            household.Id, cancellationToken);

        Assert.NotNull(persisted);
        Assert.Equal(household.Id, persisted.Id);
        Assert.Equal(household.Name, persisted.Name);
        Assert.Equal(household.Version, persisted.Version);

        var membership = Assert.Single(persisted.Members);

        Assert.Equal(owner.Id, membership.UserId);
        Assert.Equal(household.Id, membership.HouseholdId);
        Assert.Equal(HouseholdRole.Owner, membership.Role);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownHousehold_ReturnsNull()
    {
        await using var scope = fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var result = await repository.GetByIdAsync(
            Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByUserIdAsync_ReturnsOnlyUserHouseholds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var firstUser = await CreateUserAsync();
        var secondUser = await CreateUserAsync();

        var personal = new Household("Personal", firstUser.Id);
        var shared = new Household("Shared", secondUser.Id);
        var unrelated = new Household("Unrelated", secondUser.Id);

        shared.AddMember(firstUser.Id, HouseholdRole.Member);

        await using (var scope = fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IHouseholdRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            repository.Add(personal);
            repository.Add(shared);
            repository.Add(unrelated);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await using var readScope = fixture.CreateScope();

        var readRepository = readScope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var result = await readRepository.GetByUserIdAsync(
            firstUser.Id, cancellationToken);

        Assert.Equal(2, result.Count);

        Assert.Contains(result, household =>
            household.Id == personal.Id);

        Assert.Contains(result, household =>
            household.Id == shared.Id);

        Assert.DoesNotContain(result, household =>
            household.Id == unrelated.Id);
    }

    [Fact]
    public async Task GetByUserIdAsync_NoMemberships_ReturnsEmptyList()
    {
        var user = await CreateUserAsync();

        await using var scope = fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var result = await repository.GetByUserIdAsync(
            user.Id, TestContext.Current.CancellationToken);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Rename_ExistingHousehold_PersistsNameAndVersion()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var owner = await CreateUserAsync();

        var household = new Household("Personal", owner.Id);

        await PersistHouseholdAsync(household);

        await using (var scope = fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IHouseholdRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var existing = await repository.GetByIdAsync(
                household.Id, cancellationToken);

            Assert.NotNull(existing);

            existing.Rename("Family");

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await using var readScope = fixture.CreateScope();

        var readRepository = readScope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var persisted = await readRepository.GetByIdAsync(
            household.Id, cancellationToken);

        Assert.NotNull(persisted);
        Assert.Equal("Family", persisted.Name);
        Assert.Equal(2L, persisted.Version);
    }

    [Fact]
    public async Task AddMember_ExistingHousehold_PersistsMembership()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var owner = await CreateUserAsync();
        var member = await CreateUserAsync();

        var household = new Household("Personal", owner.Id);

        await PersistHouseholdAsync(household);

        await using (var scope = fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IHouseholdRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var existing = await repository.GetByIdAsync(
                household.Id, cancellationToken);

            Assert.NotNull(existing);

            existing.AddMember(member.Id, HouseholdRole.Member);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await using var readScope = fixture.CreateScope();

        var readRepository = readScope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var persisted = await readRepository.GetByIdAsync(
            household.Id, cancellationToken);

        Assert.NotNull(persisted);
        Assert.Equal(2, persisted.Members.Count);
        Assert.Equal(2L, persisted.Version);

        Assert.Contains(persisted.Members, membership =>
            membership.UserId == member.Id &&
            membership.Role == HouseholdRole.Member);
    }

    [Fact]
    public async Task RemoveMember_ExistingMembership_DeletesMembership()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var owner = await CreateUserAsync();
        var member = await CreateUserAsync();

        var household = new Household("Personal", owner.Id);
        household.AddMember(member.Id, HouseholdRole.Member);

        await PersistHouseholdAsync(household);

        await using (var scope = fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IHouseholdRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var existing = await repository.GetByIdAsync(
                household.Id, cancellationToken);

            Assert.NotNull(existing);

            existing.RemoveMember(member.Id);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await using var readScope = fixture.CreateScope();

        var readRepository = readScope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var persisted = await readRepository.GetByIdAsync(
            household.Id, cancellationToken);

        Assert.NotNull(persisted);
        Assert.Equal(3L, persisted.Version);

        var remainingMember = Assert.Single(persisted.Members);

        Assert.Equal(owner.Id, remainingMember.UserId);
        Assert.Equal(HouseholdRole.Owner, remainingMember.Role);
    }

    [Fact]
    public async Task ChangeMemberRole_ExistingMembership_PersistsRole()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var owner = await CreateUserAsync();
        var member = await CreateUserAsync();

        var household = new Household("Personal", owner.Id);
        household.AddMember(member.Id, HouseholdRole.Member);

        await PersistHouseholdAsync(household);

        await using (var scope = fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IHouseholdRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var existing = await repository.GetByIdAsync(
                household.Id, cancellationToken);

            Assert.NotNull(existing);

            existing.ChangeMemberRole(
                member.Id, HouseholdRole.Owner);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await using var readScope = fixture.CreateScope();

        var readRepository = readScope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var persisted = await readRepository.GetByIdAsync(
            household.Id, cancellationToken);

        Assert.NotNull(persisted);
        Assert.Equal(3L, persisted.Version);
        Assert.Equal(2, persisted.Members.Count);

        Assert.All(persisted.Members, membership =>
            Assert.Equal(HouseholdRole.Owner, membership.Role));
    }

    private async Task<User> CreateUserAsync()
    {
        await using var scope = fixture.CreateScope();

        var identityService = scope.ServiceProvider
            .GetRequiredService<IUserIdentityService>();

        var user = new User(
            $"{Guid.CreateVersion7()}@steward.test",
            "Integration Test User");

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

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        repository.Add(household);

        await unitOfWork.SaveChangesAsync(
            TestContext.Current.CancellationToken);
    }
}
