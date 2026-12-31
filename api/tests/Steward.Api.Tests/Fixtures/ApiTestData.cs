using Microsoft.Extensions.DependencyInjection;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;

namespace Steward.Api.Tests.Fixtures;

public sealed class ApiTestData(ApiFixture fixture)
{
    public async Task<User> CreateUserAsync(
        string displayName = "Integration Test User")
    {
        await using var scope = fixture.CreateScope();

        var identityService = scope.ServiceProvider
            .GetRequiredService<IUserIdentityService>();

        var user = new User(
            $"{Guid.CreateVersion7()}@steward.test",
            displayName);

        var errors = await identityService.CreateAsync(
            user,
            "IntegrationTest123!",
            TestContext.Current.CancellationToken);

        Assert.Empty(errors);

        return user;
    }
}
