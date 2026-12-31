using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;
using Steward.Infrastructure.Tests.Fixtures;

namespace Steward.Infrastructure.Tests.Persistence.Households;

[Collection(PostgreSqlCollection.Name)]
public sealed class UserRepositoryTests(
    PostgreSqlFixture fixture)
{
    private const string _password = "IntegrationTest123!";

    [Fact]
    public async Task CreateAsync_ValidUser_PersistsUserAndCredentials()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var email = $"{Guid.CreateVersion7()}@steward.test";
        var user = new User(email, "Integration User");

        await using (var scope = fixture.CreateScope())
        {
            var identityService = scope.ServiceProvider
                .GetRequiredService<IUserIdentityService>();

            var errors = await identityService.CreateAsync(
                user, _password, cancellationToken);

            Assert.Empty(errors);
        }

        await using var readScope = fixture.CreateScope();

        var repository = readScope.ServiceProvider
            .GetRequiredService<IUserRepository>();

        var persisted = await repository.GetByIdAsync(
            user.Id, cancellationToken);

        Assert.NotNull(persisted);
        Assert.Equal(user.Id, persisted.Id);
        Assert.Equal(email, persisted.Email);
        Assert.Equal("Integration User", persisted.DisplayName);
        Assert.Equal(email, persisted.UserName);
        Assert.Equal(email.ToUpperInvariant(), persisted.NormalizedEmail);
        Assert.Equal(email.ToUpperInvariant(), persisted.NormalizedUserName);

        Assert.False(string.IsNullOrWhiteSpace(persisted.PasswordHash));
        Assert.NotEqual(_password, persisted.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(persisted.SecurityStamp));
    }

    [Fact]
    public async Task GetByIdAsync_UnknownUser_ReturnsNull()
    {
        await using var scope = fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IUserRepository>();

        var result = await repository.GetByIdAsync(
            Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        Assert.Null(result);
    }

    [Fact]
    public async Task CheckPasswordAsync_ValidPassword_ReturnsTrue()
    {
        var user = await CreateUserAsync();

        await using var scope = fixture.CreateScope();

        var manager = scope.ServiceProvider
            .GetRequiredService<UserManager<User>>();

        var persisted = await manager.FindByIdAsync(
            user.Id.ToString());

        Assert.NotNull(persisted);

        Assert.True(await manager.CheckPasswordAsync(
            persisted, _password));
    }

    [Fact]
    public async Task CheckPasswordAsync_InvalidPassword_ReturnsFalse()
    {
        var user = await CreateUserAsync();

        await using var scope = fixture.CreateScope();

        var manager = scope.ServiceProvider
            .GetRequiredService<UserManager<User>>();

        var persisted = await manager.FindByIdAsync(
            user.Id.ToString());

        Assert.NotNull(persisted);

        Assert.False(await manager.CheckPasswordAsync(
            persisted, "IncorrectPassword123!"));
    }

    [Fact]
    public async Task FindByEmailAsync_DifferentCasing_ReturnsUser()
    {
        var user = await CreateUserAsync();

        await using var scope = fixture.CreateScope();

        var manager = scope.ServiceProvider
            .GetRequiredService<UserManager<User>>();

        var persisted = await manager.FindByEmailAsync(
            user.Email!.ToUpperInvariant());

        Assert.NotNull(persisted);
        Assert.Equal(user.Id, persisted.Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateAsync_DuplicateEmail_RejectsUser(
        bool differentCasing)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var existingUser = await CreateUserAsync();

        var email = existingUser.Email!;

        if (differentCasing)
        {
            email = email.ToUpperInvariant();
        }

        var duplicate = new User(email, "Duplicate User");

        await using (var scope = fixture.CreateScope())
        {
            var identityService = scope.ServiceProvider
                .GetRequiredService<IUserIdentityService>();

            var errors = await identityService.CreateAsync(
                duplicate, _password, cancellationToken);

            Assert.NotEmpty(errors);
        }

        await using var readScope = fixture.CreateScope();

        var repository = readScope.ServiceProvider
            .GetRequiredService<IUserRepository>();

        var persisted = await repository.GetByIdAsync(
            duplicate.Id, cancellationToken);

        Assert.Null(persisted);
    }

    [Fact]
    public async Task CreateAsync_InvalidPassword_DoesNotPersistUser()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var user = new User(
            $"{Guid.CreateVersion7()}@steward.test",
            "Integration User");

        await using (var scope = fixture.CreateScope())
        {
            var identityService = scope.ServiceProvider
                .GetRequiredService<IUserIdentityService>();

            var errors = await identityService.CreateAsync(
                user, "weak", cancellationToken);

            Assert.NotEmpty(errors);
        }

        await using var readScope = fixture.CreateScope();

        var repository = readScope.ServiceProvider
            .GetRequiredService<IUserRepository>();

        var persisted = await repository.GetByIdAsync(
            user.Id, cancellationToken);

        Assert.Null(persisted);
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
            _password,
            TestContext.Current.CancellationToken);

        Assert.Empty(errors);

        return user;
    }
}
