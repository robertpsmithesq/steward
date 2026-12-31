using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Steward.Application.Common.Interfaces;
using Steward.Application.Households.Interfaces;
using Steward.Infrastructure.Persistence;
using Steward.Infrastructure.Tests.Fixtures;

namespace Steward.Infrastructure.Tests.Persistence;

[Collection(PostgreSqlCollection.Name)]
public sealed class DatabaseTests(
    PostgreSqlFixture fixture)
{
    [Fact]
    public async Task Database_CanConnect()
    {
        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var canConnect = await context.Database.CanConnectAsync(
            TestContext.Current.CancellationToken);

        Assert.True(canConnect);
    }

    [Fact]
    public async Task Database_AllMigrationsApplied()
    {
        await using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var pendingMigrations =
            await context.Database.GetPendingMigrationsAsync(
                TestContext.Current.CancellationToken);

        Assert.Empty(pendingMigrations);

        var appliedMigrations =
            await context.Database.GetAppliedMigrationsAsync(
                TestContext.Current.CancellationToken);

        Assert.NotEmpty(appliedMigrations);
    }

    [Fact]
    public void UnitOfWork_UsesScopedDbContext()
    {
        using var scope = fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        Assert.Same(context, unitOfWork);
    }

    [Fact]
    public void DbContext_SeparateScopes_UseSeparateInstances()
    {
        using var firstScope = fixture.CreateScope();
        using var secondScope = fixture.CreateScope();

        var firstContext = firstScope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        var secondContext = secondScope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        Assert.NotSame(firstContext, secondContext);
    }

    [Fact]
    public void Repositories_CanBeResolved()
    {
        using var scope = fixture.CreateScope();

        var householdRepository = scope.ServiceProvider
            .GetRequiredService<IHouseholdRepository>();

        var userRepository = scope.ServiceProvider
            .GetRequiredService<IUserRepository>();

        Assert.NotNull(householdRepository);
        Assert.NotNull(userRepository);
    }
}
