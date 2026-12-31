using NSubstitute;
using Steward.Application.Common.Interfaces;
using Steward.Application.Common.Results;
using Steward.Application.Households.Interfaces;
using Steward.Application.Households.Services;
using Steward.Domain.Households;

namespace Steward.Application.Tests.Households.Services;

public sealed class HouseholdServiceTests
{
    private readonly IHouseholdRepository _householdRepository =
        Substitute.For<IHouseholdRepository>();

    private readonly IUserRepository _userRepository =
        Substitute.For<IUserRepository>();

    private readonly IUnitOfWork _unitOfWork =
        Substitute.For<IUnitOfWork>();

    private readonly HouseholdService _service;

    public HouseholdServiceTests()
    {
        _service = new HouseholdService(
            _householdRepository, _userRepository, _unitOfWork);
    }

    [Fact]
    public async Task CreateAsync_ExistingOwner_CreatesHousehold()
    {
        var owner = new User("sam@example.com", "Sam");

        _userRepository.GetByIdAsync(
            owner.Id, Arg.Any<CancellationToken>())
            .Returns(owner);

        var result = await _service.CreateAsync(
            "Personal", owner.Id,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Personal", result.Value.Name);

        _householdRepository.Received(1).Add(
            Arg.Is<Household>(household =>
                household.Id == result.Value.Id &&
                household.Members.Any(member =>
                    member.UserId == owner.Id &&
                    member.Role == HouseholdRole.Owner)));

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_UnknownOwner_ReturnsUnauthorized()
    {
        var result = await _service.CreateAsync(
            "Personal", Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
        Assert.Equal("household.user_not_found", result.Error.Code);

        _householdRepository.DidNotReceive()
            .Add(Arg.Any<Household>());

        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task CreateAsync_InvalidName_ReturnsValidationError(
        string? name)
    {
        var owner = new User("sam@example.com", "Sam");

        _userRepository.GetByIdAsync(
            owner.Id, Arg.Any<CancellationToken>())
            .Returns(owner);

        var result = await _service.CreateAsync(
            name!, owner.Id,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("household.invalid_name", result.Error.Code);

        _householdRepository.DidNotReceive()
            .Add(Arg.Any<Household>());

        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_NameTooLong_ReturnsValidationError()
    {
        var owner = new User("sam@example.com", "Sam");

        _userRepository.GetByIdAsync(
            owner.Id, Arg.Any<CancellationToken>())
            .Returns(owner);

        var name = new string('a', Household.MaxNameLength + 1);

        var result = await _service.CreateAsync(
            name, owner.Id,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("household.invalid_name", result.Error.Code);

        _householdRepository.DidNotReceive()
            .Add(Arg.Any<Household>());

        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetByIdAsync_HouseholdMember_ReturnsHousehold()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var userId = Guid.CreateVersion7();

        household.AddMember(userId, HouseholdRole.Member);

        _householdRepository.GetByIdAsync(
            household.Id, Arg.Any<CancellationToken>())
            .Returns(household);

        var result = await _service.GetByIdAsync(
            household.Id, userId,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(household.Id, result.Value.Id);
        Assert.Equal(household.Name, result.Value.Name);
        Assert.Equal(household.CreatedAt, result.Value.CreatedAt);
    }

    [Fact]
    public async Task GetByIdAsync_NonMember_ReturnsNotFound()
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        _householdRepository.GetByIdAsync(
            household.Id, Arg.Any<CancellationToken>())
            .Returns(household);

        var result = await _service.GetByIdAsync(
            household.Id, Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal("household.not_found", result.Error.Code);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownHousehold_ReturnsNotFound()
    {
        var result = await _service.GetByIdAsync(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal("household.not_found", result.Error.Code);
    }

    [Fact]
    public async Task GetByUserIdAsync_ExistingMemberships_ReturnsHouseholds()
    {
        var userId = Guid.CreateVersion7();

        var first = new Household("Personal", userId);
        var second = new Household("Sandbox", userId);

        _householdRepository.GetByUserIdAsync(
            userId, Arg.Any<CancellationToken>())
            .Returns(new List<Household> { first, second });

        var result = await _service.GetByUserIdAsync(
            userId, TestContext.Current.CancellationToken);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, household => household.Id == first.Id);
        Assert.Contains(result, household => household.Id == second.Id);
    }

    [Fact]
    public async Task GetByUserIdAsync_NoMemberships_ReturnsEmptyList()
    {
        var userId = Guid.CreateVersion7();

        _householdRepository.GetByUserIdAsync(
            userId, Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Household>());

        var result = await _service.GetByUserIdAsync(
            userId, TestContext.Current.CancellationToken);

        Assert.Empty(result);
    }

    [Fact]
    public async Task RenameAsync_Owner_RenamesAndPersistsHousehold()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        _householdRepository.GetByIdAsync(
            household.Id, Arg.Any<CancellationToken>())
            .Returns(household);

        var result = await _service.RenameAsync(
            household.Id, ownerId, "Family",
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Family", result.Value.Name);
        Assert.Equal("Family", household.Name);

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RenameAsync_OrdinaryMember_ReturnsForbidden()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var memberId = Guid.CreateVersion7();

        household.AddMember(memberId, HouseholdRole.Member);

        _householdRepository.GetByIdAsync(
            household.Id, Arg.Any<CancellationToken>())
            .Returns(household);

        var result = await _service.RenameAsync(
            household.Id, memberId, "Family",
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal("household.owner_required", result.Error.Code);

        Assert.Equal("Personal", household.Name);

        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RenameAsync_NonMember_ReturnsNotFound()
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        _householdRepository.GetByIdAsync(
            household.Id, Arg.Any<CancellationToken>())
            .Returns(household);

        var result = await _service.RenameAsync(
            household.Id, Guid.CreateVersion7(), "Family",
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal("household.not_found", result.Error.Code);

        Assert.Equal("Personal", household.Name);

        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RenameAsync_UnknownHousehold_ReturnsNotFound()
    {
        var result = await _service.RenameAsync(
            Guid.CreateVersion7(), Guid.CreateVersion7(), "Family",
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal("household.not_found", result.Error.Code);

        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task RenameAsync_InvalidName_ReturnsValidationError(
        string? name)
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        _householdRepository.GetByIdAsync(
            household.Id, Arg.Any<CancellationToken>())
            .Returns(household);

        var result = await _service.RenameAsync(
            household.Id, ownerId, name!,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("household.invalid_name", result.Error.Code);

        Assert.Equal("Personal", household.Name);

        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RenameAsync_NameTooLong_ReturnsValidationError()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        _householdRepository.GetByIdAsync(
            household.Id, Arg.Any<CancellationToken>())
            .Returns(household);

        var name = new string('a', Household.MaxNameLength + 1);

        var result = await _service.RenameAsync(
            household.Id, ownerId, name,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("household.invalid_name", result.Error.Code);

        Assert.Equal("Personal", household.Name);

        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
