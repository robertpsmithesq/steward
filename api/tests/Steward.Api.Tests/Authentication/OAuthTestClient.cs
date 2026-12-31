using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using Steward.Api.Tests.Fixtures;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Steward.Api.Tests.Authentication;

public static class OAuthTestClient
{
    public const string ClientId = "steward-integration-test";

    public const string RedirectUri =
        "https://localhost/oauth-test/callback";

    public static async Task RegisterAsync(ApiFixture fixture)
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var scope = fixture.CreateScope();

        var manager = scope.ServiceProvider
            .GetRequiredService<IOpenIddictApplicationManager>();

        var existing = await manager.FindByClientIdAsync(
            ClientId, cancellationToken);

        if (existing is not null)
        {
            return;
        }

        await manager.CreateAsync(
            new OpenIddictApplicationDescriptor
            {
                ClientId = ClientId,
                ClientType = ClientTypes.Public,
                ConsentType = ConsentTypes.Implicit,
                DisplayName = "Steward Integration Tests",

                RedirectUris =
                {
                    new Uri(RedirectUri)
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
            },
            cancellationToken);
    }
}
