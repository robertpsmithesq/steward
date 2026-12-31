using Steward.Domain.Households;

namespace Steward.Api.Models.Households;

public sealed record ChangeHouseholdMemberRoleRequest(
    HouseholdRole Role);
