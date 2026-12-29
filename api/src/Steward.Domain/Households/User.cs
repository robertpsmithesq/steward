using Microsoft.AspNetCore.Identity;

namespace Steward.Domain.Households;

public sealed class User : IdentityUser<Guid>
{
    public string DisplayName { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public User(string email, string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        Id = Guid.CreateVersion7();
        Email = email.Trim();
        UserName = Email;
        DisplayName = displayName.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    // Required for EF Core materialization.
    private User()
    {
        DisplayName = null!;
    }
}
