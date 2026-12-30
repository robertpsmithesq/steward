using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using Steward.Domain.Households;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Steward.Api.Controllers;

[AllowAnonymous]
public sealed class AuthorizationController(
    UserManager<User> userManager,
    SignInManager<User> signInManager,
    IOpenIddictApplicationManager applicationManager) : Controller
{
    [HttpGet("~/connect/authorize")]
    public async Task<IActionResult> Authorize(
        CancellationToken cancellationToken)
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException(
                "The authorization request could not be retrieved.");

        var application = await applicationManager.FindByClientIdAsync(
            request.ClientId!, cancellationToken);

        if (application is null ||
            !await applicationManager.HasConsentTypeAsync(
                application, ConsentTypes.Implicit, cancellationToken))
        {
            return OAuthError(
                Errors.ConsentRequired,
                "This client requires explicit consent.");
        }

        // Advanced interactive authorization is not supported yet.
        if (request.HasPromptValue(PromptValues.Login) ||
            request.HasPromptValue(PromptValues.Consent) ||
            request.HasPromptValue(PromptValues.SelectAccount) ||
            request.MaxAge is not null)
        {
            return OAuthError(
                Errors.InteractionRequired,
                "The requested interaction is not supported.");
        }

        var session = await HttpContext.AuthenticateAsync(
            IdentityConstants.ApplicationScheme);

        var user = session.Succeeded && session.Principal is not null
            ? await signInManager.ValidateSecurityStampAsync(
                session.Principal)
            : null;

        if (user is null ||
            !await signInManager.CanSignInAsync(user) ||
            await userManager.IsLockedOutAsync(user))
        {
            if (request.HasPromptValue(PromptValues.None))
            {
                return OAuthError(
                    Errors.LoginRequired,
                    "An authenticated session is required.");
            }

            return Challenge(
                new AuthenticationProperties
                {
                    RedirectUri =
                        $"{Request.PathBase}{Request.Path}{Request.QueryString}"
                },
                IdentityConstants.ApplicationScheme);
        }

        var identity = new ClaimsIdentity(
            authenticationType:
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            nameType: Claims.Name,
            roleType: Claims.Role);

        identity.SetClaim(Claims.Subject, user.Id.ToString());

        identity.SetScopes(request.GetScopes());

        if (identity.HasScope("steward_api"))
        {
            identity.SetResources("steward_api");
        }

        return SignIn(
            new ClaimsPrincipal(identity),
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    [HttpPost("~/connect/token")]
    [IgnoreAntiforgeryToken]
    [Produces("application/json")]
    public async Task<IActionResult> Exchange()
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException(
                "The token request could not be retrieved.");

        if (!request.IsAuthorizationCodeGrantType() &&
            !request.IsRefreshTokenGrantType())
        {
            return OAuthError(
                Errors.UnsupportedGrantType,
                "The specified grant type is not supported.");
        }

        var result = await HttpContext.AuthenticateAsync(
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

        if (!result.Succeeded || result.Principal is null)
        {
            return OAuthError(
                Errors.InvalidGrant,
                "The supplied token is no longer valid.");
        }

        var subject = result.Principal.GetClaim(Claims.Subject);

        if (!Guid.TryParse(subject, out var userId))
        {
            return OAuthError(
                Errors.InvalidGrant,
                "The supplied token is no longer valid.");
        }

        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null ||
            !await signInManager.CanSignInAsync(user) ||
            await userManager.IsLockedOutAsync(user))
        {
            return OAuthError(
                Errors.InvalidGrant,
                "The user is no longer permitted to authenticate.");
        }

        return SignIn(
            result.Principal,
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private IActionResult OAuthError(
        string error,
        string description)
    {
        return Forbid(
            new AuthenticationProperties(
                new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error]
                        = error,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription]
                        = description
                }),
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}
