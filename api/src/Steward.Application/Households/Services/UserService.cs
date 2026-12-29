using Steward.Application.Households.Interfaces;
using Steward.Application.Households.Models;
using Steward.Domain.Households;

namespace Steward.Application.Households.Services;

public sealed class UserService(
    IUserRepository userRepository,
    IUserIdentityService userIdentityService)
{
    public async Task<UserDto> CreateAsync(
        string email,
        string displayName,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = new User(email, displayName);

        var errors = await userIdentityService.CreateAsync(
            user, password, cancellationToken);

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                string.Join("; ", errors));
        }

        return ToDto(user);
    }

    public async Task<UserDto?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(
            userId, cancellationToken);

        return user is null ? null : ToDto(user);
    }

    private static UserDto ToDto(User user)
    {
        return new UserDto(
            user.Id,
            user.Email ?? throw new InvalidOperationException(
                "Email is required."),
            user.DisplayName,
            user.CreatedAt);
    }
}
