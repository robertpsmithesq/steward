using OpenIddict.Validation.AspNetCore;

namespace Steward.Api.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddStewardAuthentication(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        services.AddAuthentication(
            OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

        services.AddAuthorization();

        services.AddOpenIddict()
            .AddServer(options =>
            {
                options.SetAuthorizationEndpointUris("/connect/authorize");
                options.SetTokenEndpointUris("/connect/token");

                options.AllowAuthorizationCodeFlow();
                options.AllowRefreshTokenFlow();
                options.RequireProofKeyForCodeExchange();

                options.RegisterScopes("steward_api");

                options.SetAccessTokenLifetime(TimeSpan.FromMinutes(15));
                options.SetRefreshTokenLifetime(TimeSpan.FromDays(7));

                if (environment.IsDevelopment())
                {
                    options.AddDevelopmentEncryptionCertificate();
                    options.AddDevelopmentSigningCertificate();
                }
                else
                {
                    throw new InvalidOperationException(
                        "Production authentication certificates are not configured.");
                }

                options.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough();
            })
            .AddValidation(options =>
            {
                options.UseLocalServer();
                options.UseAspNetCore();
            });

        return services;
    }
}
