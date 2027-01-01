using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using Steward.Domain.Households;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Steward.Api.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddStewardAuthentication(
        this IServiceCollection services,
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        new IdentityBuilder(typeof(User), services)
            .AddSignInManager();

        services.AddAuthentication(
            OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)
            .AddIdentityCookies();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-Steward.Identity";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.Path = "/";

            options.LoginPath = "/account/login";

            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = false;
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.StewardApi, policy =>
            {
                policy.AddAuthenticationSchemes(
                    OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

                policy.RequireAuthenticatedUser();

                policy.RequireAssertion(context =>
                    context.User.HasScope("steward_api"));

                policy.RequireAssertion(context =>
                    Guid.TryParse(
                        context.User.GetClaim(Claims.Subject),
                        out var userId) &&
                    userId != Guid.Empty);
            });
        });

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

                if (!environment.IsDevelopment() &&
                    !environment.IsEnvironment("Testing"))
                {
                    var issuer = ProductionIssuerValidator.Validate(
                        configuration["Authentication:Issuer"]);

                    options.SetIssuer(issuer);
                }

                if (environment.IsEnvironment("Testing"))
                {
                    options.AddEphemeralEncryptionKey();
                    options.AddEphemeralSigningKey();
                }
                else if (environment.IsDevelopment())
                {
                    options.AddDevelopmentEncryptionCertificate();
                    options.AddDevelopmentSigningCertificate();
                }
                else
                {
                    var signingCertificate = ProductionCertificateLoader.Load(
                        configuration,
                        "Authentication:Signing",
                        X509KeyUsageFlags.DigitalSignature);

                    var encryptionCertificate = ProductionCertificateLoader.Load(
                        configuration,
                        "Authentication:Encryption",
                        X509KeyUsageFlags.KeyEncipherment);

                    if (signingCertificate.Thumbprint ==
                        encryptionCertificate.Thumbprint)
                    {
                        signingCertificate.Dispose();
                        encryptionCertificate.Dispose();

                        throw new InvalidOperationException(
                            "Signing and encryption certificates must be distinct.");
                    }

                    options.AddSigningCertificate(signingCertificate);
                    options.AddEncryptionCertificate(encryptionCertificate);
                }

                options.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough();
            })
            .AddValidation(options =>
            {
                options.UseLocalServer();
                options.UseAspNetCore();

                options.AddAudiences("steward_api");
            });

        return services;
    }
}
