using Steward.Domain.Households;

namespace Steward.Application.Households.Models;

public sealed record HouseholdMemberDto(
    Guid Id,
    Guid HouseholdId,
    Guid UserId,
    HouseholdRole Role,
    DateTimeOffset CreatedAt);
