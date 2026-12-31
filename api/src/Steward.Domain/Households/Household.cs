namespace Steward.Domain.Households;

public sealed class Household
{
    public const int MaxNameLength = 200;

    private readonly List<HouseholdMember> _members = [];

    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public long Version { get; private set; }

    public IReadOnlyCollection<HouseholdMember> Members =>
        _members.AsReadOnly();

    public Household(string name, Guid ownerUserId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(ownerUserId, Guid.Empty);

        Id = Guid.CreateVersion7();
        Name = ValidateName(name);
        CreatedAt = DateTimeOffset.UtcNow;
        Version = 1;

        _members.Add(new HouseholdMember(
            Id,
            ownerUserId,
            HouseholdRole.Owner));
    }

    // Required for EF Core materialization.
    private Household()
    {
        Name = null!;
    }

    public void Rename(string name)
    {
        Name = ValidateName(name);

        IncrementVersion();
    }

    public void AddMember(Guid userId, HouseholdRole role)
    {
        if (_members.Any(member => member.UserId == userId))
        {
            throw new InvalidOperationException(
                "The user is already a household member.");
        }

        _members.Add(new HouseholdMember(Id, userId, role));

        IncrementVersion();
    }

    public void RemoveMember(Guid userId)
    {
        var member = GetMember(userId);

        EnsureOwnerCanBeRemoved(member);

        _members.Remove(member);

        IncrementVersion();
    }

    public void ChangeMemberRole(Guid userId, HouseholdRole role)
    {
        var member = GetMember(userId);

        if (role != HouseholdRole.Owner)
        {
            EnsureOwnerCanBeRemoved(member);
        }

        member.ChangeRole(role);

        IncrementVersion();
    }

    private HouseholdMember GetMember(Guid userId)
    {
        return _members.SingleOrDefault(member => member.UserId == userId)
            ?? throw new InvalidOperationException(
                "The user is not a member of this household.");
    }

    private void EnsureOwnerCanBeRemoved(HouseholdMember member)
    {
        if (member.Role == HouseholdRole.Owner &&
            _members.Count(m => m.Role == HouseholdRole.Owner) == 1)
        {
            throw new InvalidOperationException(
                "The household must have at least one owner.");
        }
    }

    private static string ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var normalizedName = name.Trim();

        if (normalizedName.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"Household name cannot exceed {MaxNameLength} characters.",
                nameof(name));
        }

        return normalizedName;
    }

    private void IncrementVersion()
    {
        Version++;
    }
}
