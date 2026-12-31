using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;

namespace Steward.Api.Tests.Authentication;

public sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(
        options, logger, encoder)
{
    public const string SchemeName = "StewardTest";
    public const string UserIdHeader = "X-Test-User-Id";
    public const string ScopeHeader = "X-Test-Scope";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(UserIdHeader, out var values))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!Guid.TryParse(values.ToString(), out var userId) ||
            userId == Guid.Empty)
        {
            return Task.FromResult(
                AuthenticateResult.Fail("Invalid test user ID."));
        }

        var identity = new ClaimsIdentity(SchemeName);

        identity.SetClaim(
            OpenIddictConstants.Claims.Subject,
            userId.ToString());

        if (Request.Headers.TryGetValue(ScopeHeader, out var scopes))
        {
            identity.SetScopes(
                scopes.ToString().Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries));
        }

        var principal = new ClaimsPrincipal(identity);

        var ticket = new AuthenticationTicket(
            principal, SchemeName);

        return Task.FromResult(
            AuthenticateResult.Success(ticket));
    }
}
