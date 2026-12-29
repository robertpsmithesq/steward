namespace Steward.Domain.Households;

public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public string DisplayName { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public User(string email, string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        Id = Guid.CreateVersion7();
        Email = email.Trim();
        DisplayName = displayName.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    private User()
    {
        Email = null!;
        DisplayName = null!;
    }
}
