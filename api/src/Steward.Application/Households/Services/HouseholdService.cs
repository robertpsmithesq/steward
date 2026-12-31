using Steward.Application.Common.Exceptions;
using Steward.Application.Common.Interfaces;
using Steward.Application.Common.Results;
using Steward.Application.Households.Interfaces;
using Steward.Application.Households.Models;
using Steward.Domain.Households;

namespace Steward.Application.Households.Services;

public sealed class HouseholdService(
    IHouseholdRepository householdRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<HouseholdDto>> CreateAsync(
        string name,
        Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        var owner = await userRepository.GetByIdAsync(
            ownerUserId, cancellationToken);

        if (owner is null)
        {
            return Result<HouseholdDto>.Failure(
                HouseholdErrors.UserNotFound);
        }

        if (!IsValidName(name))
        {
            return Result<HouseholdDto>.Failure(
                HouseholdErrors.InvalidName);
        }

        var household = new Household(name, ownerUserId);

        householdRepository.Add(household);

        return await PersistAsync(
            ToDto(household), cancellationToken);
    }

    public async Task<Result<HouseholdDto>> GetByIdAsync(
        Guid householdId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var household = await householdRepository.GetByIdAsync(
            householdId, cancellationToken);

        if (household is null ||
            !household.Members.Any(member => member.UserId == userId))
        {
            return Result<HouseholdDto>.Failure(
                HouseholdErrors.NotFound);
        }

        return Result<HouseholdDto>.Success(ToDto(household));
    }

    public async Task<IReadOnlyList<HouseholdDto>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var households = await householdRepository.GetByUserIdAsync(
            userId, cancellationToken);

        return households.Select(ToDto).ToList();
    }

    public async Task<Result<HouseholdDto>> RenameAsync(
        Guid householdId,
        Guid userId,
        string name,
        CancellationToken cancellationToken = default)
    {
        var household = await householdRepository.GetByIdAsync(
            householdId, cancellationToken);

        var authorizationError = ValidateOwnerAccess(household, userId);

        if (authorizationError is not null)
        {
            return Result<HouseholdDto>.Failure(authorizationError);
        }

        if (!IsValidName(name))
        {
            return Result<HouseholdDto>.Failure(
                HouseholdErrors.InvalidName);
        }

        household!.Rename(name);

        return await PersistAsync(
            ToDto(household), cancellationToken);
    }

    public async Task<Result<IReadOnlyList<HouseholdMemberDto>>> GetMembersAsync(
        Guid householdId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var household = await householdRepository.GetByIdAsync(
            householdId, cancellationToken);

        if (household is null ||
            !household.Members.Any(member => member.UserId == userId))
        {
            return Result<IReadOnlyList<HouseholdMemberDto>>.Failure(
                HouseholdErrors.NotFound);
        }

        var members = household.Members
            .Select(ToMemberDto)
            .ToList();

        return Result<IReadOnlyList<HouseholdMemberDto>>.Success(members);
    }

    public async Task<Result<HouseholdMemberDto>> AddMemberAsync(
        Guid householdId,
        Guid userId,
        Guid targetUserId,
        HouseholdRole role,
        CancellationToken cancellationToken = default)
    {
        var household = await householdRepository.GetByIdAsync(
            householdId, cancellationToken);

        var authorizationError = ValidateOwnerAccess(household, userId);

        if (authorizationError is not null)
        {
            return Result<HouseholdMemberDto>.Failure(authorizationError);
        }

        if (!Enum.IsDefined(role))
        {
            return Result<HouseholdMemberDto>.Failure(
                HouseholdErrors.InvalidRole);
        }

        if (household!.Members.Any(member => member.UserId == targetUserId))
        {
            return Result<HouseholdMemberDto>.Failure(
                HouseholdErrors.AlreadyMember);
        }

        var targetUser = await userRepository.GetByIdAsync(
            targetUserId, cancellationToken);

        if (targetUser is null)
        {
            return Result<HouseholdMemberDto>.Failure(
                HouseholdErrors.TargetUserNotFound);
        }

        household.AddMember(targetUserId, role);

        var member = household.Members.Single(
            member => member.UserId == targetUserId);

        return await PersistAsync(
            ToMemberDto(member), cancellationToken);
    }

    public async Task<Result<HouseholdMemberDto>> RemoveMemberAsync(
        Guid householdId,
        Guid userId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        var household = await householdRepository.GetByIdAsync(
            householdId, cancellationToken);

        var authorizationError = ValidateOwnerAccess(household, userId);

        if (authorizationError is not null)
        {
            return Result<HouseholdMemberDto>.Failure(authorizationError);
        }

        var member = household!.Members.SingleOrDefault(
            member => member.UserId == targetUserId);

        if (member is null)
        {
            return Result<HouseholdMemberDto>.Failure(
                HouseholdErrors.MemberNotFound);
        }

        if (IsLastOwner(household, member))
        {
            return Result<HouseholdMemberDto>.Failure(
                HouseholdErrors.LastOwner);
        }

        var removedMember = ToMemberDto(member);

        household.RemoveMember(targetUserId);

        return await PersistAsync(
            removedMember, cancellationToken);
    }

    public async Task<Result<HouseholdMemberDto>> ChangeMemberRoleAsync(
        Guid householdId,
        Guid userId,
        Guid targetUserId,
        HouseholdRole role,
        CancellationToken cancellationToken = default)
    {
        var household = await householdRepository.GetByIdAsync(
            householdId, cancellationToken);

        var authorizationError = ValidateOwnerAccess(household, userId);

        if (authorizationError is not null)
        {
            return Result<HouseholdMemberDto>.Failure(authorizationError);
        }

        if (!Enum.IsDefined(role))
        {
            return Result<HouseholdMemberDto>.Failure(
                HouseholdErrors.InvalidRole);
        }

        var member = household!.Members.SingleOrDefault(
            member => member.UserId == targetUserId);

        if (member is null)
        {
            return Result<HouseholdMemberDto>.Failure(
                HouseholdErrors.MemberNotFound);
        }

        if (role != HouseholdRole.Owner && IsLastOwner(household, member))
        {
            return Result<HouseholdMemberDto>.Failure(
                HouseholdErrors.LastOwner);
        }

        household.ChangeMemberRole(targetUserId, role);

        return await PersistAsync(
            ToMemberDto(member), cancellationToken);
    }

    private static HouseholdDto ToDto(Household household)
    {
        return new HouseholdDto(
            household.Id,
            household.Name,
            household.CreatedAt);
    }

    private static bool IsValidName(string? name)
    {
        return !string.IsNullOrWhiteSpace(name) &&
            name.Trim().Length <= Household.MaxNameLength;
    }

    private static ApplicationError? ValidateOwnerAccess(
        Household? household,
        Guid userId)
    {
        var member = household?.Members.SingleOrDefault(
            member => member.UserId == userId);

        if (member is null)
        {
            return HouseholdErrors.NotFound;
        }

        if (member.Role != HouseholdRole.Owner)
        {
            return HouseholdErrors.OwnerRequired;
        }

        return null;
    }

    private static bool IsLastOwner(
        Household household,
        HouseholdMember member)
    {
        return member.Role == HouseholdRole.Owner &&
            household.Members.Count(
                member => member.Role == HouseholdRole.Owner) == 1;
    }

    private async Task<Result<T>> PersistAsync<T>(
        T value,
        CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<T>.Success(value);
        }
        catch (ConcurrencyException)
        {
            return Result<T>.Failure(
                HouseholdErrors.ConcurrencyConflict);
        }
    }

    private static HouseholdMemberDto ToMemberDto(
        HouseholdMember member)
    {
        return new HouseholdMemberDto(
            member.Id,
            member.HouseholdId,
            member.UserId,
            member.Role,
            member.CreatedAt);
    }
}
