using Steward.Domain.Households;

namespace Steward.Application.Households.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
