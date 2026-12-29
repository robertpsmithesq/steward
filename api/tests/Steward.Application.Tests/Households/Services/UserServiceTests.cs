using NSubstitute;
using Steward.Application.Households.Interfaces;
using Steward.Application.Households.Services;
using Steward.Domain.Households;

namespace Steward.Application.Tests.Households.Services;

public sealed class UserServiceTests
{
    private readonly IUserRepository _userRepository =
        Substitute.For<IUserRepository>();

    private readonly IUserIdentityService _userIdentityService =
        Substitute.For<IUserIdentityService>();

    private readonly UserService _service;

    public UserServiceTests()
    {
        _service = new UserService(
            _userRepository, _userIdentityService);
    }

    [Fact]
    public async Task CreateAsync_ValidArguments_CreatesUser()
    {
        const string password = "ExamplePassword123!";

        _userIdentityService.CreateAsync(
            Arg.Any<User>(),
            password,
            Arg.Any<CancellationToken>())
            .Returns(Array.Empty<string>());

        var result = await _service.CreateAsync(
            "sam@example.com", "Sam", password,
            TestContext.Current.CancellationToken);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("sam@example.com", result.Email);
        Assert.Equal("Sam", result.DisplayName);

        await _userIdentityService.Received(1).CreateAsync(
            Arg.Is<User>(user => user.Id == result.Id),
            password,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_IdentityRejectsUser_ThrowsException()
    {
        _userIdentityService.CreateAsync(
            Arg.Any<User>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>())
            .Returns(new[] { "User creation failed." });

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.CreateAsync(
                    "sam@example.com", "Sam", "password",
                    TestContext.Current.CancellationToken));

        Assert.Equal("User creation failed.", exception.Message);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingUser_ReturnsUser()
    {
        var user = new User("sam@example.com", "Sam");

        _userRepository.GetByIdAsync(
            user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        var result = await _service.GetByIdAsync(
            user.Id, TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal(user.Email, result.Email);
        Assert.Equal(user.DisplayName, result.DisplayName);
        Assert.Equal(user.CreatedAt, result.CreatedAt);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownUser_ReturnsNull()
    {
        var result = await _service.GetByIdAsync(
            Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        Assert.Null(result);
    }
}
