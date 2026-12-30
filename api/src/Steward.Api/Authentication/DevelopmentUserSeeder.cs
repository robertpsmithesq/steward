using Microsoft.AspNetCore.Identity;
using Steward.Application.Households.Services;
using Steward.Domain.Households;

namespace Steward.Api.Authentication;

internal static class DevelopmentUserSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var email = configuration["DevelopmentUser:Email"];
        var displayName = configuration["DevelopmentUser:DisplayName"];
        var password = configuration["DevelopmentUser:Password"];

        if (email is null && displayName is null && password is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(displayName) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Development user configuration is incomplete.");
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
            return;
        }

        await userService.CreateAsync(
            email,
            displayName,
            password,
            cancellationToken);
    }
}
