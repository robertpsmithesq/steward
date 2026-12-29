using Steward.Domain.Households;

namespace Steward.Domain.Tests.Households;

public sealed class UserTests
{
    [Fact]
    public void Constructor_ValidArguments_CreatesUser()
    {
        var user = new User("sam@example.com", "Sam");

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("sam@example.com", user.Email);
        Assert.Equal("Sam", user.DisplayName);
        Assert.Equal(TimeSpan.Zero, user.CreatedAt.Offset);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_InvalidEmail_ThrowsException(string? email)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => new User(email!, "Sam"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_InvalidDisplayName_ThrowsException(
        string? displayName)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => new User("sam@example.com", displayName!));
    }

    [Fact]
    public void Constructor_WhitespaceInArguments_TrimsValues()
    {
        var user = new User(" sam@example.com ", " Sam ");

        Assert.Equal("sam@example.com", user.Email);
        Assert.Equal("Sam", user.DisplayName);
    }
}
