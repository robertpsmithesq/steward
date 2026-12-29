using Microsoft.Extensions.DependencyInjection;
using Steward.Application.Households.Services;

namespace Steward.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<UserService>();
        services.AddScoped<HouseholdService>();

        return services;
    }
}
