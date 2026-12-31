using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Steward.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Steward.Api.Tests.Fixtures;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:18")
            .WithDatabase("steward_api_test")
            .WithUsername("steward")
            .WithPassword("steward_test")
            .Build();

    private StewardApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(
            TestContext.Current.CancellationToken);

        _factory = new StewardApiFactory(
            _container.GetConnectionString());

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<StewardDbContext>();

        // Ensure the API is connected to the disposable
        // database before applying any migrations.
        var connection = context.Database.GetDbConnection();

        Assert.Equal(
            "steward_api_test",
            connection.Database);

        Assert.Equal(
            _container.GetMappedPublicPort(5432).ToString(),
            new Npgsql.NpgsqlConnectionStringBuilder(
                connection.ConnectionString).Port.ToString());

        await context.Database.MigrateAsync(
            TestContext.Current.CancellationToken);
    }

    public HttpClient CreateClient()
    {
        return _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
                HandleCookies = false
            });
    }

    public AsyncServiceScope CreateScope()
    {
        return _factory.Services.CreateAsyncScope();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_factory is not null)
            {
                await _factory.DisposeAsync();
            }
        }
        finally
        {
            await _container.DisposeAsync();
        }
    }
}
