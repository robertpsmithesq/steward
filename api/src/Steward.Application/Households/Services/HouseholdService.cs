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

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<HouseholdDto>.Success(ToDto(household));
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

        var member = household?.Members.SingleOrDefault(
            member => member.UserId == userId);

        if (household is null || member is null)
        {
            return Result<HouseholdDto>.Failure(
                HouseholdErrors.NotFound);
        }

        if (member.Role != HouseholdRole.Owner)
        {
            return Result<HouseholdDto>.Failure(
                HouseholdErrors.OwnerRequired);
        }

        if (!IsValidName(name))
        {
            return Result<HouseholdDto>.Failure(
                HouseholdErrors.InvalidName);
        }

        household.Rename(name);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<HouseholdDto>.Success(ToDto(household));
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
}
