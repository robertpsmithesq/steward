using System.Security.Claims;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Steward.Api.Authentication;

internal static class ClaimsPrincipalExtensions
{
    public static Guid GetRequiredUserId(
        this ClaimsPrincipal principal)
    {
        if (!Guid.TryParse(
                principal.GetClaim(Claims.Subject),
                out var userId) ||
            userId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "The authenticated principal has no valid user identifier.");
        }

        return userId;
    }
}
