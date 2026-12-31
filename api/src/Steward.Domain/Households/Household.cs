namespace Steward.Domain.Households;

public sealed class Household
{
    private readonly List<HouseholdMember> _members = [];
    public const int MaxNameLength = 200;

    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<HouseholdMember> Members =>
        _members.AsReadOnly();

    public Household(string name, Guid ownerUserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfEqual(ownerUserId, Guid.Empty);

        Id = Guid.CreateVersion7();
        Name = name.Trim();
        CreatedAt = DateTimeOffset.UtcNow;

        _members.Add(new HouseholdMember(
            Id,
            ownerUserId,
            HouseholdRole.Owner));
    }

    private Household(string name)
    {
        Name = ValidateName(name);
    }

    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = ValidateName(name);
    }

    public void AddMember(Guid userId, HouseholdRole role)
    {
        if (_members.Any(member => member.UserId == userId))
        {
            throw new InvalidOperationException(
                "The user is already a member of this household.");
        }

        _members.Add(new HouseholdMember(Id, userId, role));
    }

    public void RemoveMember(Guid userId)
    {
        var member = GetMember(userId);

        EnsureOwnerCanBeRemoved(member);

        _members.Remove(member);
    }

    public void ChangeMemberRole(Guid userId, HouseholdRole role)
    {
        var member = GetMember(userId);

        if (role != HouseholdRole.Owner)
        {
            EnsureOwnerCanBeRemoved(member);
        }

        member.ChangeRole(role);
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
}
