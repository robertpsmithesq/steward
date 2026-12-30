using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Steward.Api.OpenApi;

internal sealed class OAuthSecuritySchemeTransformer
    : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();

        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["OAuth2"] =
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Description = "Steward OAuth 2.0 authentication",
                Flows = new OpenApiOAuthFlows
                {
                    AuthorizationCode = new OpenApiOAuthFlow
                    {
                        AuthorizationUrl = new Uri(
                            "/connect/authorize", UriKind.Relative),
                        TokenUrl = new Uri(
                            "/connect/token", UriKind.Relative),
                        Scopes = new Dictionary<string, string>
                        {
                            ["openid"] = "Authenticate your identity",
                            ["offline_access"] = "Refresh access tokens",
                            ["steward_api"] = "Access the Steward API"
                        }
                    }
                }
            };

        return Task.CompletedTask;
    }
}
