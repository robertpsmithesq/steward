using Steward.Application.Common.Interfaces;
using Steward.Application.Households.Interfaces;
using Steward.Application.Households.Models;
using Steward.Domain.Households;

namespace Steward.Application.Households.Services;

public sealed class UserService(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<UserDto> CreateAsync(
        string email,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        var user = new User(email, displayName);

        var existingUser = await userRepository.GetByEmailAsync(
            user.Email ?? throw new InvalidOperationException("Email is required."),
            cancellationToken);

        if (existingUser is not null)
        {
            throw new InvalidOperationException(
                "A user with this email already exists.");
        }

        userRepository.Add(user);

        await unitOfWork.SaveChangesAsync(cancellationToken);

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
            user.Email ?? throw new InvalidOperationException("Email is required."),
            user.DisplayName,
            user.CreatedAt);
    }
}
