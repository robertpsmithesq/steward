using Microsoft.EntityFrameworkCore;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;

namespace Steward.Infrastructure.Persistence.Repositories.Households;

internal sealed class UserRepository(
    StewardDbContext context) : IUserRepository
{
    public Task<User?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return context.Users.SingleOrDefaultAsync(
            user => user.Id == id,
            cancellationToken);
    }
}
