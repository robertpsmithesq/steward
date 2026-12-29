namespace Steward.Application.Households.Models;

public sealed record UserDto(
    Guid Id,
    string Email,
    string DisplayName,
    DateTimeOffset CreatedAt);
