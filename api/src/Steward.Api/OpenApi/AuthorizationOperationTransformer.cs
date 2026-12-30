using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Steward.Api.Authentication;

namespace Steward.Api.OpenApi;

internal sealed class AuthorizationOperationTransformer
    : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var metadata =
            context.Description.ActionDescriptor.EndpointMetadata;

        if (metadata.OfType<IAllowAnonymous>().Any())
        {
            return Task.CompletedTask;
        }

        var requiresAuthorization = metadata
            .OfType<IAuthorizeData>()
            .Any(attribute =>
                attribute.Policy == AuthorizationPolicies.StewardApi);

        if (!requiresAuthorization)
        {
            return Task.CompletedTask;
        }

        operation.Security ??= [];

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(
                "OAuth2", context.Document)] = ["steward_api"]
        });

        return Task.CompletedTask;
    }
}
