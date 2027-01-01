using Microsoft.AspNetCore.HttpOverrides;

namespace Steward.Api.Hosting;

public static class ReverseProxyExtensions
{
    public static IServiceCollection AddStewardReverseProxy(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>(
            "ReverseProxy:Enabled"))
        {
            return services;
        }

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedProto;

            options.ForwardLimit = 1;

            // Railway does not guarantee stable ingress proxy IPs.
            // All services in the deployment environment must be trusted.
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
        });

        return services;
    }

    public static WebApplication UseStewardReverseProxy(
        this WebApplication app)
    {
        if (app.Configuration.GetValue<bool>(
            "ReverseProxy:Enabled"))
        {
            app.UseForwardedHeaders();
        }

        return app;
    }
}
