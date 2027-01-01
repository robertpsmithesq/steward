using Microsoft.AspNetCore.Identity;
using Steward.Application.Households.Services;
using Steward.Domain.Households;

namespace Steward.Api.Administration;

internal static class CreateUserCommand
{
    public static async Task ExecuteAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var email = configuration["Administration:User:Email"];
        var displayName = configuration["Administration:User:DisplayName"];
        var password = configuration["Administration:User:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(displayName) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Administrative user configuration is incomplete.");
        }

        await using var scope = services.CreateAsyncScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<User>>();

        var userService = scope.ServiceProvider
            .GetRequiredService<UserService>();

        var existingUser = await userManager.FindByEmailAsync(
            email.Trim());

        if (existingUser is not null)
        {
            throw new InvalidOperationException(
                "A user with the supplied email already exists.");
        }

        await userService.CreateAsync(
            email,
            displayName,
            password,
            cancellationToken);

        Console.WriteLine("User created successfully.");
    }
}
