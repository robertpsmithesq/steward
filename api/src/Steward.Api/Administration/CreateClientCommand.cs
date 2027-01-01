using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Steward.Api.Administration;

internal static class CreateClientCommand
{
    public static async Task ExecuteAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var clientId = configuration["Administration:Client:Id"];
        var displayName = configuration["Administration:Client:DisplayName"];
        var redirectUri = configuration["Administration:Client:RedirectUri"];

        if (string.IsNullOrWhiteSpace(clientId) ||
            string.IsNullOrWhiteSpace(displayName))
        {
            throw new InvalidOperationException(
                "Administrative client configuration is incomplete.");
        }

        if (!Uri.TryCreate(
                redirectUri,
                UriKind.Absolute,
                out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new InvalidOperationException(
                "A valid HTTPS client redirect URI is required.");
        }

        await using var scope = services.CreateAsyncScope();

        var manager = scope.ServiceProvider
            .GetRequiredService<IOpenIddictApplicationManager>();

        var existingClient = await manager.FindByClientIdAsync(
            clientId, cancellationToken);

        if (existingClient is not null)
        {
            throw new InvalidOperationException(
                "An application with the supplied client ID already exists.");
        }

        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            DisplayName = displayName,
            ClientType = ClientTypes.Public,
            ConsentType = ConsentTypes.Implicit,

            RedirectUris =
            {
                uri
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

        await manager.CreateAsync(
            descriptor,
            cancellationToken);

        Console.WriteLine("OAuth client created successfully.");
    }
}
