using NSubstitute;
using Steward.Application.Common.Interfaces;
using Steward.Application.Households.Interfaces;
using Steward.Application.Households.Services;
using Steward.Domain.Households;

namespace Steward.Application.Tests.Households.Services;

public sealed class UserServiceTests
{
    private readonly IUserRepository _userRepository =
        Substitute.For<IUserRepository>();

    private readonly IUnitOfWork _unitOfWork =
        Substitute.For<IUnitOfWork>();

    private readonly UserService _service;

    public UserServiceTests()
    {
        _service = new UserService(_userRepository, _unitOfWork);
    }

    [Fact]
    public async Task CreateAsync_NewEmail_CreatesAndPersistsUser()
    {
        var result = await _service.CreateAsync(
            "sam@example.com", "Sam", TestContext.Current.CancellationToken);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("sam@example.com", result.Email);
        Assert.Equal("Sam", result.DisplayName);

        _userRepository.Received(1).Add(
            Arg.Is<User>(user => user.Id == result.Id));

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_ExistingEmail_RejectsCreation()
    {
        const string email = "sam@example.com";
        var existingUser = new User(email, "Sam");

        _userRepository.GetByEmailAsync(
            email,
            Arg.Any<CancellationToken>())
            .Returns(existingUser);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateAsync(
                email, "Another User",
                TestContext.Current.CancellationToken));

        _userRepository.DidNotReceive().Add(Arg.Any<User>());

        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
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
