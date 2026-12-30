using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Steward.Application.Common.Interfaces;
using Steward.Application.Households.Interfaces;
using Steward.Domain.Households;
using Steward.Infrastructure.Identity;
using Steward.Infrastructure.Persistence;
using Steward.Infrastructure.Persistence.Repositories.Households;

namespace Steward.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<StewardDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
            options.UseOpenIddict();
        });

        services.AddOpenIddict()
            .AddCore(options =>
            {
                options.UseEntityFrameworkCore()
                    .UseDbContext<StewardDbContext>();
            });

        services.AddIdentityCore<User>(options =>
        {
            options.User.RequireUniqueEmail = true;

            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(15);
        })
        .AddEntityFrameworkStores<StewardDbContext>();

        services.AddScoped<IHouseholdRepository, HouseholdRepository>();
        services.AddScoped<IUserRepository, UserRepository>();

        services.AddScoped<IUnitOfWork>(provider =>
            provider.GetRequiredService<StewardDbContext>());

        services.AddScoped<IUserIdentityService, UserIdentityService>();

        services.AddHealthChecks()
            .AddDbContextCheck<StewardDbContext>(
                name: "postgresql",
                tags: ["ready"]);

        return services;
    }
}
