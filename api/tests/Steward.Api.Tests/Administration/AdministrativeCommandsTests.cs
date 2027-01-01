using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using Steward.Api.Administration;
using Steward.Api.Tests.Fixtures;
using Steward.Domain.Households;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Steward.Api.Tests.Administration;

[Collection(ApiCollection.Name)]
public sealed class AdministrativeCommandsTests(ApiFixture fixture)
{
    private const string _password = "StewardTest123!";

    [Fact]
    public async Task CreateUser_WithValidConfiguration_CreatesUser()
    {
        var email = CreateEmail();
        var configuration = CreateUserConfiguration(email);

        await ExecuteAsync("create-user", configuration);

        await using var scope = fixture.CreateScope();

        var manager = scope.ServiceProvider
            .GetRequiredService<UserManager<User>>();

        var user = await manager.FindByEmailAsync(email);

        Assert.NotNull(user);
        Assert.Equal(email, user.Email);
        Assert.Equal("Administrative Test User", user.DisplayName);
        Assert.True(await manager.CheckPasswordAsync(user, _password));
    }

    [Fact]
    public async Task CreateUser_WithDuplicateEmail_Throws()
    {
        var configuration = CreateUserConfiguration(CreateEmail());

        await ExecuteAsync("create-user", configuration);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ExecuteAsync("create-user", configuration));
    }

    [Fact]
    public async Task CreateUser_WithMissingConfiguration_Throws()
    {
        var configuration = new ConfigurationBuilder().Build();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ExecuteAsync("create-user", configuration));
    }

    [Fact]
    public async Task CreateUser_WithInvalidPassword_Throws()
    {
        var email = CreateEmail();

        var configuration = CreateUserConfiguration(
            email,
            password: "weak");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ExecuteAsync("create-user", configuration));

        await using var scope = fixture.CreateScope();

        var manager = scope.ServiceProvider
            .GetRequiredService<UserManager<User>>();

        Assert.Null(await manager.FindByEmailAsync(email));
    }

    [Fact]
    public async Task CreateClient_WithValidConfiguration_CreatesClient()
    {
        var clientId = CreateClientId();
        var configuration = CreateClientConfiguration(clientId);

        await ExecuteAsync("create-client", configuration);

        await using var scope = fixture.CreateScope();

        var manager = scope.ServiceProvider
            .GetRequiredService<IOpenIddictApplicationManager>();

        var cancellationToken = TestContext.Current.CancellationToken;

        var client = await manager.FindByClientIdAsync(
            clientId,
            cancellationToken);

        Assert.NotNull(client);

        Assert.Equal(
            ClientTypes.Public,
            await manager.GetClientTypeAsync(
                client, cancellationToken));

        Assert.Equal(
            ConsentTypes.Implicit,
            await manager.GetConsentTypeAsync(
                client, cancellationToken));

        var redirectUris = await manager.GetRedirectUrisAsync(
            client, cancellationToken);

        Assert.Single(redirectUris);
        Assert.Contains(
            "https://steward.example.com/callback",
            redirectUris);

        var permissions = await manager.GetPermissionsAsync(
            client, cancellationToken);

        Assert.Contains(
            Permissions.Endpoints.Authorization, permissions);

        Assert.Contains(
            Permissions.Endpoints.Token, permissions);

        Assert.Contains(
            Permissions.GrantTypes.AuthorizationCode, permissions);

        Assert.Contains(
            Permissions.GrantTypes.RefreshToken, permissions);

        Assert.Contains(
            Permissions.ResponseTypes.Code, permissions);

        Assert.Contains(
            Permissions.Prefixes.Scope + "steward_api", permissions);

        Assert.DoesNotContain(
            Permissions.GrantTypes.Password, permissions);

        Assert.DoesNotContain(
            Permissions.GrantTypes.ClientCredentials, permissions);

        var requirements = await manager.GetRequirementsAsync(
            client, cancellationToken);

        Assert.Contains(
            Requirements.Features.ProofKeyForCodeExchange,
            requirements);
    }

    [Fact]
    public async Task CreateClient_WithDuplicateClientId_Throws()
    {
        var configuration = CreateClientConfiguration(
            CreateClientId());

        await ExecuteAsync("create-client", configuration);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ExecuteAsync("create-client", configuration));
    }

    [Fact]
    public async Task CreateClient_WithMissingConfiguration_Throws()
    {
        var configuration = new ConfigurationBuilder().Build();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ExecuteAsync("create-client", configuration));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-uri")]
    [InlineData("/callback")]
    [InlineData("http://steward.example.com/callback")]
    [InlineData("https://steward.example.com/callback#fragment")]
    [InlineData("https://user:password@steward.example.com/callback")]
    public async Task CreateClient_WithInvalidRedirectUri_Throws(
        string redirectUri)
    {
        var configuration = CreateClientConfiguration(
            CreateClientId(),
            redirectUri);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ExecuteAsync("create-client", configuration));
    }

    [Fact]
    public async Task Execute_WithUnknownCommand_Throws()
    {
        var configuration = new ConfigurationBuilder().Build();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ExecuteAsync("unknown-command", configuration));
    }

    [Fact]
    public async Task Execute_WithMissingCommand_Throws()
    {
        var configuration = new ConfigurationBuilder().Build();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            AdministrativeCommands.ExecuteAsync(
                ["admin"],
                fixture.Services,
                configuration,
                TestContext.Current.CancellationToken));
    }

    private Task ExecuteAsync(
        string command,
        IConfiguration configuration)
    {
        return AdministrativeCommands.ExecuteAsync(
            ["admin", command],
            fixture.Services,
            configuration,
            TestContext.Current.CancellationToken);
    }

    private static IConfiguration CreateUserConfiguration(
        string email,
        string password = _password)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Administration:User:Email"] = email,
                ["Administration:User:DisplayName"] =
                    "Administrative Test User",
                ["Administration:User:Password"] = password
            })
            .Build();
    }

    private static IConfiguration CreateClientConfiguration(
        string clientId,
        string redirectUri = "https://steward.example.com/callback")
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Administration:Client:Id"] = clientId,
                ["Administration:Client:DisplayName"] =
                    "Administrative Test Client",
                ["Administration:Client:RedirectUri"] = redirectUri
            })
            .Build();
    }

    private static string CreateEmail()
    {
        return $"{Guid.NewGuid():N}@example.com";
    }

    private static string CreateClientId()
    {
        return $"steward-test-{Guid.NewGuid():N}";
    }
}
