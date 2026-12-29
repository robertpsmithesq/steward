using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Steward.Infrastructure.Persistence;

namespace Steward.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<StewardDbContext>(options =>
            options.UseNpgsql(connectionString));

        return services;
    }
}
