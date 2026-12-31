using Steward.Application.Common.Results;

namespace Steward.Application.Households;

internal static class HouseholdErrors
{
    public static readonly ApplicationError NotFound = new(
        "household.not_found",
        "The specified household was not found.",
        ErrorType.NotFound);

    public static readonly ApplicationError OwnerRequired = new(
        "household.owner_required",
        "Only a household owner may perform this operation.",
        ErrorType.Forbidden);

    public static readonly ApplicationError InvalidName = new(
        "household.invalid_name",
        "The household name must contain between 1 and 200 characters.",
        ErrorType.Validation);

    public static readonly ApplicationError UserNotFound = new(
        "household.user_not_found",
        "The authenticated user no longer exists.",
        ErrorType.Unauthorized);
}
