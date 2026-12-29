namespace Steward.Application.Households.Models;

public sealed record HouseholdDto(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt);
