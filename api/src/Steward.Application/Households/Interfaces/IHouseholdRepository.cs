using Steward.Domain.Households;

namespace Steward.Application.Households.Interfaces;

public interface IHouseholdRepository
{
    Task<Household?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Household>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    void Add(Household household);
}
