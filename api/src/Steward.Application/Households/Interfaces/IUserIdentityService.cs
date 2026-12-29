using Steward.Domain.Households;

namespace Steward.Application.Households.Interfaces;

public interface IUserIdentityService
{
    Task<IReadOnlyList<string>> CreateAsync(
        User user,
        string password,
        CancellationToken cancellationToken = default);
}
