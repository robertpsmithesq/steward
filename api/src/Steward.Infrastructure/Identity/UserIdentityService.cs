using Microsoft.AspNetCore.Identity;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;

namespace Steward.Infrastructure.Identity;

internal sealed class UserIdentityService(
    UserManager<User> userManager) : IUserIdentityService
{
    public async Task<IReadOnlyList<string>> CreateAsync(
        User user,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = await userManager.CreateAsync(user, password);

        return result.Errors
            .Select(error => error.Description)
            .ToList();
    }
}
