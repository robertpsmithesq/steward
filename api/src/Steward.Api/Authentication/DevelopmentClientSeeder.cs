using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Steward.Api.Authentication;

internal static class DevelopmentClientSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();

        var manager = scope.ServiceProvider
            .GetRequiredService<IOpenIddictApplicationManager>();

        const string clientId = "steward-dev";

        var existingClient = await manager.FindByClientIdAsync(
            clientId, cancellationToken);

        if (existingClient is not null)
        {
            return;
        }

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        var redirectUri = configuration["DevelopmentOAuth:RedirectUri"]
            ?? "https://localhost:7042/scalar/v1";

        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            DisplayName = "Steward Scalar Development Client",
            ClientType = ClientTypes.Public,
            ConsentType = ConsentTypes.Implicit,

            RedirectUris =
            {
                new Uri(redirectUri)
            },

            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,

                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,

                Permissions.ResponseTypes.Code,

                Permissions.Prefixes.Scope + "steward_api"
            },

            Requirements =
            {
                Requirements.Features.ProofKeyForCodeExchange
            }
        };

        await manager.CreateAsync(descriptor, cancellationToken);
    }
}
