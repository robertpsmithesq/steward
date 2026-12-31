using Microsoft.Extensions.DependencyInjection;
using Steward.Application.Common.Interfaces;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;

namespace Steward.Api.Tests.Fixtures;

public sealed class ApiTestData(ApiFixture fixture)
{
    public async Task<User> CreateUserAsync(
        string displayName = "Integration Test User",
        string password = "IntegrationTest123!")
    {
        await using var scope = fixture.CreateScope();

        var identityService = scope.ServiceProvider
            .GetRequiredService<IUserIdentityService>();

        var user = new User(
            $"{Guid.CreateVersion7()}@steward.test",
            displayName);

        var errors = await identityService.CreateAsync(
            user,
            password,
            TestContext.Current.CancellationToken);

        Assert.Empty(errors);

        return user;
    }

    public async Task<Household> CreateHouseholdAsync(
        Guid ownerId,
        string name = "Integration Household",
        params Guid[] memberIds)
    {
        await using var scope = fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        var household = new Household(name, ownerId);

        foreach (var memberId in memberIds)
        {
            household.AddMember(memberId, HouseholdRole.Member);
        }

        repository.Add(household);

        await unitOfWork.SaveChangesAsync(
            TestContext.Current.CancellationToken);

        return household;
    }

    public async Task<Household> GetHouseholdAsync(Guid householdId)
    {
        await using var scope = fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var household = await repository.GetByIdAsync(
            householdId,
            TestContext.Current.CancellationToken);

        Assert.NotNull(household);

        return household;
    }
}
