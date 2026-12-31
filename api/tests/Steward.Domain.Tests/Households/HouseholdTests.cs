using Steward.Domain.Households;

namespace Steward.Domain.Tests.Households;

public sealed class HouseholdTests
{
    [Fact]
    public void Constructor_ValidArguments_CreatesHouseholdWithOwner()
    {
        var ownerId = Guid.CreateVersion7();

        var household = new Household("Personal Finances", ownerId);

        Assert.NotEqual(Guid.Empty, household.Id);
        Assert.Equal("Personal Finances", household.Name);
        Assert.Equal(TimeSpan.Zero, household.CreatedAt.Offset);

        var member = Assert.Single(household.Members);

        Assert.NotEqual(Guid.Empty, member.Id);
        Assert.Equal(household.Id, member.HouseholdId);
        Assert.Equal(ownerId, member.UserId);
        Assert.Equal(HouseholdRole.Owner, member.Role);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_InvalidName_ThrowsException(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => new Household(name!, Guid.CreateVersion7()));
    }

    [Fact]
    public void Constructor_EmptyOwnerId_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Household("Personal", Guid.Empty));
    }

    [Fact]
    public void Rename_ValidName_UpdatesName()
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        household.Rename(" Family Finances ");

        Assert.Equal("Family Finances", household.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Rename_InvalidName_PreservesExistingName(string? name)
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        Assert.ThrowsAny<ArgumentException>(
            () => household.Rename(name!));

        Assert.Equal("Personal", household.Name);
    }

    [Fact]
    public void AddMember_NewUser_AddsMembership()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var userId = Guid.CreateVersion7();

        household.AddMember(userId, HouseholdRole.Member);

        Assert.Equal(2, household.Members.Count);
        Assert.Contains(household.Members, member =>
            member.UserId == userId &&
            member.Role == HouseholdRole.Member);
    }

    [Fact]
    public void AddMember_ExistingUser_ThrowsException()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        Assert.Throws<InvalidOperationException>(
            () => household.AddMember(ownerId, HouseholdRole.Member));

        Assert.Single(household.Members);
    }

    [Fact]
    public void AddMember_EmptyUserId_ThrowsException()
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        Assert.Throws<ArgumentOutOfRangeException>(
            () => household.AddMember(Guid.Empty, HouseholdRole.Member));

        Assert.Single(household.Members);
    }

    [Fact]
    public void AddMember_InvalidRole_ThrowsException()
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        Assert.Throws<ArgumentOutOfRangeException>(
            () => household.AddMember(Guid.CreateVersion7(), (HouseholdRole)0));

        Assert.Single(household.Members);
    }

    [Fact]
    public void RemoveMember_OrdinaryMember_RemovesMembership()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var userId = Guid.CreateVersion7();

        household.AddMember(userId, HouseholdRole.Member);

        household.RemoveMember(userId);

        Assert.Single(household.Members);
        Assert.DoesNotContain(household.Members, member =>
            member.UserId == userId);
    }

    [Fact]
    public void RemoveMember_LastOwner_ThrowsException()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        Assert.Throws<InvalidOperationException>(
            () => household.RemoveMember(ownerId));

        Assert.Single(household.Members);
    }

    [Fact]
    public void RemoveMember_MultipleOwners_AllowsOwnerRemoval()
    {
        var ownerId = Guid.CreateVersion7();
        var secondOwnerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        household.AddMember(secondOwnerId, HouseholdRole.Owner);

        household.RemoveMember(ownerId);

        var remainingMember = Assert.Single(household.Members);

        Assert.Equal(secondOwnerId, remainingMember.UserId);
        Assert.Equal(HouseholdRole.Owner, remainingMember.Role);
    }

    [Fact]
    public void RemoveMember_UnknownUser_ThrowsException()
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        Assert.Throws<InvalidOperationException>(
            () => household.RemoveMember(Guid.CreateVersion7()));
    }

    [Fact]
    public void ChangeMemberRole_OrdinaryMember_AllowsPromotion()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var userId = Guid.CreateVersion7();

        household.AddMember(userId, HouseholdRole.Member);

        household.ChangeMemberRole(userId, HouseholdRole.Owner);

        Assert.All(household.Members, member =>
            Assert.Equal(HouseholdRole.Owner, member.Role));
    }

    [Fact]
    public void ChangeMemberRole_LastOwner_RejectsDemotion()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        Assert.Throws<InvalidOperationException>(
            () => household.ChangeMemberRole(ownerId, HouseholdRole.Member));

        Assert.Equal(HouseholdRole.Owner, Assert.Single(household.Members).Role);
    }

    [Fact]
    public void ChangeMemberRole_MultipleOwners_AllowsDemotion()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);

        household.AddMember(Guid.CreateVersion7(), HouseholdRole.Owner);

        household.ChangeMemberRole(ownerId, HouseholdRole.Member);

        Assert.Single(household.Members, member =>
            member.Role == HouseholdRole.Owner);
    }

    [Fact]
    public void ChangeMemberRole_UnknownUser_ThrowsException()
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        Assert.Throws<InvalidOperationException>(
            () => household.ChangeMemberRole(
                Guid.CreateVersion7(), HouseholdRole.Owner));
    }

    [Fact]
    public void ChangeMemberRole_InvalidRole_PreservesExistingRole()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var userId = Guid.CreateVersion7();

        household.AddMember(userId, HouseholdRole.Member);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => household.ChangeMemberRole(userId, (HouseholdRole)0));

        Assert.Contains(household.Members, member =>
            member.UserId == userId &&
            member.Role == HouseholdRole.Member);
    }

    [Fact]
    public void Constructor_NewHousehold_InitializesVersion()
    {
        var household = new Household("Personal", Guid.CreateVersion7());

        Assert.Equal(1L, household.Version);
    }

    [Fact]
    public void Rename_ValidName_IncrementsVersion()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var originalVersion = household.Version;

        household.Rename("Family");

        Assert.Equal(originalVersion + 1, household.Version);
    }

    [Fact]
    public void AddMember_NewMember_IncrementsVersion()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var originalVersion = household.Version;

        household.AddMember(
            Guid.CreateVersion7(),
            HouseholdRole.Member);

        Assert.Equal(originalVersion + 1, household.Version);
    }

    [Fact]
    public void RemoveMember_ExistingMember_IncrementsVersion()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var memberId = Guid.CreateVersion7();

        household.AddMember(memberId, HouseholdRole.Member);

        var originalVersion = household.Version;

        household.RemoveMember(memberId);

        Assert.Equal(originalVersion + 1, household.Version);
    }

    [Fact]
    public void ChangeMemberRole_ValidChange_IncrementsVersion()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var memberId = Guid.CreateVersion7();

        household.AddMember(memberId, HouseholdRole.Member);

        var originalVersion = household.Version;

        household.ChangeMemberRole(memberId, HouseholdRole.Owner);

        Assert.Equal(originalVersion + 1, household.Version);
    }

    [Fact]
    public void RemoveMember_LastOwner_DoesNotIncrementVersion()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var originalVersion = household.Version;

        Assert.Throws<InvalidOperationException>(
            () => household.RemoveMember(ownerId));

        Assert.Equal(originalVersion, household.Version);
    }

    [Fact]
    public void ChangeMemberRole_LastOwner_DoesNotIncrementVersion()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var originalVersion = household.Version;

        Assert.Throws<InvalidOperationException>(
            () => household.ChangeMemberRole(
                ownerId, HouseholdRole.Member));

        Assert.Equal(originalVersion, household.Version);
    }

    [Fact]
    public void AddMember_DuplicateMember_DoesNotIncrementVersion()
    {
        var ownerId = Guid.CreateVersion7();
        var household = new Household("Personal", ownerId);
        var originalVersion = household.Version;

        Assert.Throws<InvalidOperationException>(
            () => household.AddMember(
                ownerId, HouseholdRole.Member));

        Assert.Equal(originalVersion, household.Version);
    }

    [Fact]
    public void Rename_InvalidName_DoesNotIncrementVersion()
    {
        var household = new Household("Personal", Guid.CreateVersion7());
        var originalVersion = household.Version;

        Assert.Throws<ArgumentException>(
            () => household.Rename("   "));

        Assert.Equal(originalVersion, household.Version);
    }
}
