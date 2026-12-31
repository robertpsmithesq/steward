using Steward.Domain.Households;

namespace Steward.Api.Models.Households;

public sealed record AddHouseholdMemberRequest(
    Guid UserId,
    HouseholdRole Role);
