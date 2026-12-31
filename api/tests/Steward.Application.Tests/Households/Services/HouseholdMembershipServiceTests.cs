using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Steward.Application.Common.Exceptions;
using Steward.Application.Common.Interfaces;
using Steward.Application.Common.Results;
using Steward.Application.Households.Interfaces;
using Steward.Application.Households.Services;
using Steward.Domain.Households;

namespace Steward.Application.Tests.Households.Services;

public sealed class HouseholdMembershipServiceTests
{
    private readonly IHouseholdRepository _householdRepository =
        Substitute.For<IHouseholdRepository>();

    private readonly IUserRepository _userRepository =
        Substitute.For<IUserRepository>();

    private readonly IUnitOfWork _unitOfWork =
        Substitute.For<IUnitOfWork>();

    private readonly HouseholdService _service;

    public HouseholdMembershipServiceTests()
    {
        _service = new HouseholdService(
            _householdRepository, _userRepository, _unitOfWork);
    }

    // Member retrieval

    [Theory]
    [InlineData(HouseholdRole.Owner)]
    [InlineData(HouseholdRole.Member)]
    public async Task GetMembersAsync_HouseholdMember_ReturnsMembers(
        HouseholdRole callerRole)
    {
        var ownerId = Guid.CreateVersion7();
        var memberId = Guid.CreateVersion7();

        var household = new Household("Personal", ownerId);
        household.AddMember(memberId, HouseholdRole.Member);

        RegisterHousehold(household);

        var callerId = callerRole == HouseholdRole.Owner
            ? ownerId
            : memberId;

        var result = await _service.GetMembersAsync(
            household.Id, callerId,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);

        Assert.Contains(result.Value, member =>
            member.UserId == ownerId &&
            member.Role == HouseholdRole.Owner);

        Assert.Contains(result.Value, member =>
            member.UserId == memberId &&
            member.Role == HouseholdRole.Member);

        await AssertNoSaveAsync();
    }

    [Fact]
    public async Task GetMembersAsync_NonMember_ReturnsNotFound()
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        RegisterHousehold(household);

        var result = await _service.GetMembersAsync(
            household.Id, Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        AssertError(result, ErrorType.NotFound, "household.not_found");

        await AssertNoSaveAsync();
    }

    [Fact]
    public async Task GetMembersAsync_UnknownHousehold_ReturnsNotFound()
    {
        var result = await _service.GetMembersAsync(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        AssertError(result, ErrorType.NotFound, "household.not_found");

        await AssertNoSaveAsync();
    }

    // Member creation

    [Theory]
    [InlineData(HouseholdRole.Member)]
    [InlineData(HouseholdRole.Owner)]
    public async Task AddMemberAsync_Owner_AddsAndPersistsMember(
        HouseholdRole role)
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var targetUser = new User("alex@example.com", "Alex");
        var originalVersion = household.Version;

        RegisterHousehold(household);
        RegisterUser(targetUser);

        var result = await _service.AddMemberAsync(
            household.Id, ownerId, targetUser.Id, role,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(targetUser.Id, result.Value.UserId);
        Assert.Equal(household.Id, result.Value.HouseholdId);
        Assert.Equal(role, result.Value.Role);

        Assert.Contains(household.Members, member =>
            member.Id == result.Value.Id &&
            member.UserId == targetUser.Id &&
            member.Role == role);

        Assert.Equal(originalVersion + 1, household.Version);

        await AssertSingleSaveAsync();
    }

    [Fact]
    public async Task AddMemberAsync_DuplicateMember_ReturnsConflict()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var originalVersion = household.Version;

        RegisterHousehold(household);

        var result = await _service.AddMemberAsync(
            household.Id, ownerId, ownerId, HouseholdRole.Member,
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.Conflict, "household.already_member");

        Assert.Single(household.Members);
        Assert.Equal(originalVersion, household.Version);

        await AssertNoSaveAsync();
    }

    [Fact]
    public async Task AddMemberAsync_UnknownUser_ReturnsNotFound()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var originalVersion = household.Version;

        RegisterHousehold(household);

        var result = await _service.AddMemberAsync(
            household.Id, ownerId, Guid.CreateVersion7(),
            HouseholdRole.Member,
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.NotFound, "household.target_user_not_found");

        Assert.Single(household.Members);
        Assert.Equal(originalVersion, household.Version);

        await AssertNoSaveAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public async Task AddMemberAsync_InvalidRole_ReturnsValidationError(
        int role)
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var originalVersion = household.Version;

        RegisterHousehold(household);

        var result = await _service.AddMemberAsync(
            household.Id, ownerId, Guid.CreateVersion7(),
            (HouseholdRole)role,
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.Validation, "household.invalid_role");

        Assert.Single(household.Members);
        Assert.Equal(originalVersion, household.Version);

        await AssertNoSaveAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AddMemberAsync_UnauthorizedCaller_RejectsOperation(
        bool isMember)
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var callerId = Guid.CreateVersion7();

        if (isMember)
        {
            household.AddMember(callerId, HouseholdRole.Member);
        }

        var originalVersion = household.Version;
        var originalCount = household.Members.Count;

        RegisterHousehold(household);

        var result = await _service.AddMemberAsync(
            household.Id, callerId, Guid.CreateVersion7(),
            HouseholdRole.Member,
            TestContext.Current.CancellationToken);

        AssertAccessDenied(result, isMember);

        Assert.Equal(originalCount, household.Members.Count);
        Assert.Equal(originalVersion, household.Version);

        await _userRepository.DidNotReceive().GetByIdAsync(
            Arg.Any<Guid>(), Arg.Any<CancellationToken>());

        await AssertNoSaveAsync();
    }

    [Fact]
    public async Task AddMemberAsync_UnknownHousehold_ReturnsNotFound()
    {
        var result = await _service.AddMemberAsync(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(), HouseholdRole.Member,
            TestContext.Current.CancellationToken);

        AssertError(result, ErrorType.NotFound, "household.not_found");

        await AssertNoSaveAsync();
    }

    // Member removal

    [Fact]
    public async Task RemoveMemberAsync_Owner_RemovesAndPersistsMember()
    {
        var ownerId = Guid.CreateVersion7();
        var memberId = Guid.CreateVersion7();

        var household = new Household("Personal", ownerId);
        household.AddMember(memberId, HouseholdRole.Member);

        var originalVersion = household.Version;

        RegisterHousehold(household);

        var result = await _service.RemoveMemberAsync(
            household.Id, ownerId, memberId,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(memberId, result.Value.UserId);

        Assert.DoesNotContain(household.Members,
            member => member.UserId == memberId);

        Assert.Single(household.Members);
        Assert.Equal(originalVersion + 1, household.Version);

        await AssertSingleSaveAsync();
    }

    [Fact]
    public async Task RemoveMemberAsync_OwnerWithAnotherOwner_CanRemoveSelf()
    {
        var ownerId = Guid.CreateVersion7();
        var secondOwnerId = Guid.CreateVersion7();

        var household = new Household("Personal", ownerId);
        household.AddMember(secondOwnerId, HouseholdRole.Owner);

        RegisterHousehold(household);

        var result = await _service.RemoveMemberAsync(
            household.Id, ownerId, ownerId,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        var remainingMember = Assert.Single(household.Members);

        Assert.Equal(secondOwnerId, remainingMember.UserId);
        Assert.Equal(HouseholdRole.Owner, remainingMember.Role);

        await AssertSingleSaveAsync();
    }

    [Fact]
    public async Task RemoveMemberAsync_LastOwner_ReturnsConflict()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var originalVersion = household.Version;

        RegisterHousehold(household);

        var result = await _service.RemoveMemberAsync(
            household.Id, ownerId, ownerId,
            TestContext.Current.CancellationToken);

        AssertError(result, ErrorType.Conflict, "household.last_owner");

        Assert.Single(household.Members);
        Assert.Equal(originalVersion, household.Version);

        await AssertNoSaveAsync();
    }

    [Fact]
    public async Task RemoveMemberAsync_UnknownMember_ReturnsNotFound()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        RegisterHousehold(household);

        var result = await _service.RemoveMemberAsync(
            household.Id, ownerId, Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.NotFound, "household.member_not_found");

        await AssertNoSaveAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RemoveMemberAsync_UnauthorizedCaller_RejectsOperation(
        bool isMember)
    {
        var ownerId = Guid.CreateVersion7();
        var callerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        if (isMember)
        {
            household.AddMember(callerId, HouseholdRole.Member);
        }

        var originalVersion = household.Version;
        var originalCount = household.Members.Count;

        RegisterHousehold(household);

        var result = await _service.RemoveMemberAsync(
            household.Id, callerId, ownerId,
            TestContext.Current.CancellationToken);

        AssertAccessDenied(result, isMember);

        Assert.Equal(originalCount, household.Members.Count);
        Assert.Equal(originalVersion, household.Version);

        await AssertNoSaveAsync();
    }

    [Fact]
    public async Task RemoveMemberAsync_UnknownHousehold_ReturnsNotFound()
    {
        var result = await _service.RemoveMemberAsync(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            TestContext.Current.CancellationToken);

        AssertError(result, ErrorType.NotFound, "household.not_found");

        await AssertNoSaveAsync();
    }

    // Role changes

    [Theory]
    [InlineData(HouseholdRole.Member, HouseholdRole.Owner)]
    [InlineData(HouseholdRole.Owner, HouseholdRole.Member)]
    public async Task ChangeMemberRoleAsync_Owner_ChangesAndPersistsRole(
        HouseholdRole originalRole,
        HouseholdRole newRole)
    {
        var ownerId = Guid.CreateVersion7();
        var memberId = Guid.CreateVersion7();

        var household = new Household("Personal", ownerId);
        household.AddMember(memberId, originalRole);

        var originalVersion = household.Version;

        RegisterHousehold(household);

        var result = await _service.ChangeMemberRoleAsync(
            household.Id, ownerId, memberId, newRole,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(memberId, result.Value.UserId);
        Assert.Equal(newRole, result.Value.Role);

        var member = household.Members.Single(
            member => member.UserId == memberId);

        Assert.Equal(newRole, member.Role);
        Assert.Equal(originalVersion + 1, household.Version);

        await AssertSingleSaveAsync();
    }

    [Fact]
    public async Task ChangeMemberRoleAsync_LastOwner_ReturnsConflict()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var originalVersion = household.Version;

        RegisterHousehold(household);

        var result = await _service.ChangeMemberRoleAsync(
            household.Id, ownerId, ownerId, HouseholdRole.Member,
            TestContext.Current.CancellationToken);

        AssertError(result, ErrorType.Conflict, "household.last_owner");

        Assert.Equal(
            HouseholdRole.Owner,
            Assert.Single(household.Members).Role);

        Assert.Equal(originalVersion, household.Version);

        await AssertNoSaveAsync();
    }

    [Fact]
    public async Task ChangeMemberRoleAsync_UnknownMember_ReturnsNotFound()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        RegisterHousehold(household);

        var result = await _service.ChangeMemberRoleAsync(
            household.Id, ownerId, Guid.CreateVersion7(),
            HouseholdRole.Member,
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.NotFound, "household.member_not_found");

        await AssertNoSaveAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public async Task ChangeMemberRoleAsync_InvalidRole_ReturnsValidationError(
        int role)
    {
        var ownerId = Guid.CreateVersion7();
        var memberId = Guid.CreateVersion7();

        var household = new Household("Personal", ownerId);
        household.AddMember(memberId, HouseholdRole.Member);

        var originalVersion = household.Version;

        RegisterHousehold(household);

        var result = await _service.ChangeMemberRoleAsync(
            household.Id, ownerId, memberId, (HouseholdRole)role,
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.Validation, "household.invalid_role");

        var member = household.Members.Single(
            member => member.UserId == memberId);

        Assert.Equal(HouseholdRole.Member, member.Role);
        Assert.Equal(originalVersion, household.Version);

        await AssertNoSaveAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChangeMemberRoleAsync_UnauthorizedCaller_RejectsOperation(
        bool isMember)
    {
        var ownerId = Guid.CreateVersion7();
        var callerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        if (isMember)
        {
            household.AddMember(callerId, HouseholdRole.Member);
        }

        var originalVersion = household.Version;

        RegisterHousehold(household);

        var result = await _service.ChangeMemberRoleAsync(
            household.Id, callerId, ownerId, HouseholdRole.Member,
            TestContext.Current.CancellationToken);

        AssertAccessDenied(result, isMember);

        var owner = household.Members.Single(
            member => member.UserId == ownerId);

        Assert.Equal(HouseholdRole.Owner, owner.Role);
        Assert.Equal(originalVersion, household.Version);

        await AssertNoSaveAsync();
    }

    [Fact]
    public async Task ChangeMemberRoleAsync_UnknownHousehold_ReturnsNotFound()
    {
        var result = await _service.ChangeMemberRoleAsync(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(), HouseholdRole.Member,
            TestContext.Current.CancellationToken);

        AssertError(result, ErrorType.NotFound, "household.not_found");

        await AssertNoSaveAsync();
    }

    // Concurrency handling

    [Fact]
    public async Task AddMemberAsync_ConcurrentUpdate_ReturnsConflict()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var targetUser = new User("alex@example.com", "Alex");

        RegisterHousehold(household);
        RegisterUser(targetUser);
        ConfigureConcurrencyFailure();

        var result = await _service.AddMemberAsync(
            household.Id, ownerId, targetUser.Id,
            HouseholdRole.Member,
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.Conflict, "household.concurrency_conflict");

        await AssertSingleSaveAsync();
    }

    [Fact]
    public async Task RemoveMemberAsync_ConcurrentUpdate_ReturnsConflict()
    {
        var ownerId = Guid.CreateVersion7();
        var memberId = Guid.CreateVersion7();

        var household = new Household("Personal", ownerId);
        household.AddMember(memberId, HouseholdRole.Member);

        RegisterHousehold(household);
        ConfigureConcurrencyFailure();

        var result = await _service.RemoveMemberAsync(
            household.Id, ownerId, memberId,
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.Conflict, "household.concurrency_conflict");

        await AssertSingleSaveAsync();
    }

    [Fact]
    public async Task ChangeMemberRoleAsync_ConcurrentUpdate_ReturnsConflict()
    {
        var ownerId = Guid.CreateVersion7();
        var memberId = Guid.CreateVersion7();

        var household = new Household("Personal", ownerId);
        household.AddMember(memberId, HouseholdRole.Member);

        RegisterHousehold(household);
        ConfigureConcurrencyFailure();

        var result = await _service.ChangeMemberRoleAsync(
            household.Id, ownerId, memberId, HouseholdRole.Owner,
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.Conflict, "household.concurrency_conflict");

        await AssertSingleSaveAsync();
    }

    [Fact]
    public async Task RenameAsync_ConcurrentUpdate_ReturnsConflict()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        RegisterHousehold(household);
        ConfigureConcurrencyFailure();

        var result = await _service.RenameAsync(
            household.Id, ownerId, "Family",
            TestContext.Current.CancellationToken);

        AssertError(
            result, ErrorType.Conflict, "household.concurrency_conflict");

        await AssertSingleSaveAsync();
    }

    // Test helpers

    private void RegisterHousehold(Household household)
    {
        _householdRepository.GetByIdAsync(
            household.Id, Arg.Any<CancellationToken>())
            .Returns(household);
    }

    private void RegisterUser(User user)
    {
        _userRepository.GetByIdAsync(
            user.Id, Arg.Any<CancellationToken>())
            .Returns(user);
    }

    private void ConfigureConcurrencyFailure()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConcurrencyException(
                "Concurrent update.",
                new InvalidOperationException("Simulated conflict.")));
    }

    private async Task AssertNoSaveAsync()
    {
        await _unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private async Task AssertSingleSaveAsync()
    {
        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static void AssertError<T>(
        Result<T> result,
        ErrorType expectedType,
        string expectedCode)
    {
        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(expectedType, result.Error.Type);
        Assert.Equal(expectedCode, result.Error.Code);
    }

    private static void AssertAccessDenied<T>(
        Result<T> result,
        bool isMember)
    {
        if (isMember)
        {
            AssertError(
                result, ErrorType.Forbidden, "household.owner_required");
        }
        else
        {
            AssertError(
                result, ErrorType.NotFound, "household.not_found");
        }
    }
}
