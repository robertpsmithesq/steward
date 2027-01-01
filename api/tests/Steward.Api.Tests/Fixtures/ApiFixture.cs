using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Steward.Api.Authentication;
using Steward.Api.Tests.Authentication;
using Steward.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Steward.Api.Tests.Fixtures;

public sealed class ApiFixture : IAsyncLifetime
{
    public IServiceProvider Services => _factory.Services;
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:18")
            .WithDatabase("steward_api_test")
            .WithUsername("steward")
            .WithPassword("steward_test")
            .Build();

    private StewardApiFactory _factory = null!;

    private WebApplicationFactory<Program> _authenticatedFactory = null!;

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

        _authenticatedFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication()
                    .AddScheme<
                        AuthenticationSchemeOptions,
                        TestAuthenticationHandler>(
                        TestAuthenticationHandler.SchemeName,
                        _ => { });

                services.PostConfigure<AuthorizationOptions>(options =>
                {
                    var originalPolicy = options.GetPolicy(
                        AuthorizationPolicies.StewardApi)
                        ?? throw new InvalidOperationException(
                            "The Steward API authorization policy was not found.");

                    var testPolicy = new AuthorizationPolicy(
                        originalPolicy.Requirements,
                        [TestAuthenticationHandler.SchemeName]);

                    options.AddPolicy(
                        AuthorizationPolicies.StewardApi,
                        testPolicy);
                });
            });
        });
    }

    public HttpClient CreateClient(bool handleCookies = false)
    {
        return _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
                HandleCookies = handleCookies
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
            if (_authenticatedFactory is not null)
            {
                await _authenticatedFactory.DisposeAsync();
            }
        }
        finally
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

    public HttpClient CreateAuthenticatedClient(
        Guid userId,
        string scope = "steward_api")
    {
        var client = _authenticatedFactory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
                HandleCookies = false
            });

        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            userId.ToString());

        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.ScopeHeader,
            scope);

        return client;
    }
}
