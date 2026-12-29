using Steward.Application.Common.Interfaces;
using Steward.Application.Households.Interfaces;
using Steward.Application.Households.Models;
using Steward.Domain.Households;

namespace Steward.Application.Households.Services;

public sealed class HouseholdService(
    IHouseholdRepository householdRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<HouseholdDto> CreateAsync(
        string name,
        Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        var owner = await userRepository.GetByIdAsync(
            ownerUserId, cancellationToken);

        if (owner is null)
        {
            throw new InvalidOperationException(
                "The specified owner does not exist.");
        }

        var household = new Household(name, ownerUserId);

        householdRepository.Add(household);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToDto(household);
    }

    public async Task<HouseholdDto?> GetByIdAsync(
        Guid householdId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var household = await householdRepository.GetByIdAsync(
            householdId, cancellationToken);

        if (household is null ||
            !household.Members.Any(member => member.UserId == userId))
        {
            return null;
        }

        return ToDto(household);
    }

    public async Task<IReadOnlyList<HouseholdDto>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var households = await householdRepository.GetByUserIdAsync(
            userId, cancellationToken);

        return households.Select(ToDto).ToList();
    }

    public async Task<HouseholdDto?> RenameAsync(
        Guid householdId,
        Guid userId,
        string name,
        CancellationToken cancellationToken = default)
    {
        var household = await householdRepository.GetByIdAsync(
            householdId, cancellationToken);

        if (household is null ||
            !household.Members.Any(member =>
                member.UserId == userId &&
                member.Role == HouseholdRole.Owner))
        {
            return null;
        }

        household.Rename(name);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToDto(household);
    }

    private static HouseholdDto ToDto(Household household)
    {
        return new HouseholdDto(
            household.Id,
            household.Name,
            household.CreatedAt);
    }
}
