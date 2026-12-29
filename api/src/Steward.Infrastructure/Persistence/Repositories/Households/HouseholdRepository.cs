using Microsoft.EntityFrameworkCore;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;

namespace Steward.Infrastructure.Persistence.Repositories.Households;

internal sealed class HouseholdRepository(
    StewardDbContext context) : IHouseholdRepository
{
    public Task<Household?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return context.Households
            .Include(household => household.Members)
            .SingleOrDefaultAsync(
                household => household.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Household>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await context.Households
            .Include(household => household.Members)
            .Where(household => household.Members
                .Any(member => member.UserId == userId))
            .OrderBy(household => household.Name)
            .ToListAsync(cancellationToken);
    }

    public void Add(Household household)
    {
        context.Households.Add(household);
    }
}
