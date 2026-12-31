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

    public static readonly ApplicationError MemberNotFound = new(
        "household.member_not_found",
        "The specified household member was not found.",
        ErrorType.NotFound);

    public static readonly ApplicationError AlreadyMember = new(
        "household.already_member",
        "The specified user is already a household member.",
        ErrorType.Conflict);

    public static readonly ApplicationError LastOwner = new(
        "household.last_owner",
        "The household must have at least one owner.",
        ErrorType.Conflict);

    public static readonly ApplicationError InvalidRole = new(
        "household.invalid_role",
        "The specified household role is invalid.",
        ErrorType.Validation);

    public static readonly ApplicationError TargetUserNotFound = new(
        "household.target_user_not_found",
        "The specified user was not found.",
        ErrorType.NotFound);

    public static readonly ApplicationError ConcurrencyConflict = new(
        "household.concurrency_conflict",
        "The household was modified by another operation. Refresh and try again.",
        ErrorType.Conflict);
}
