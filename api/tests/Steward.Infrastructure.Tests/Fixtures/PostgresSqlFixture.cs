using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Steward.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Steward.Infrastructure.Tests.Fixtures;

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    public string ConnectionString => _container.GetConnectionString();
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:18")
            .WithDatabase("steward_test")
            .WithUsername("steward")
            .WithPassword("steward_test")
            .Build();

    private ServiceProvider _serviceProvider = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(
            TestContext.Current.CancellationToken);

        var services = new ServiceCollection();

        services.AddLogging();

        services.AddInfrastructure(
            _container.GetConnectionString());

        _serviceProvider = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });

        await using var scope =
            _serviceProvider.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        await context.Database.MigrateAsync(
            TestContext.Current.CancellationToken);
    }

    public AsyncServiceScope CreateScope()
    {
        return _serviceProvider.CreateAsyncScope();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_serviceProvider is not null)
            {
                await _serviceProvider.DisposeAsync();
            }
        }
        finally
        {
            await _container.DisposeAsync();
        }
    }
}
