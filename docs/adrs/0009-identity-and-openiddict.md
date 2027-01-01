# ADR 0009: Identity integration and standards-based authentication

- Status: Accepted (authentication foundation implemented)
- Date: 2026-12-29
- Amends: ADR 0003 and the authentication-server rationale in ADR 0004

## Context

Steward is an API-first modular monolith serving a future React application, MCP server and other clients. We want standard authentication protocols without maintaining custom token issuance, refresh-token lifecycle or signing infrastructure. We prefer one user entity over separate credential and domain records.

## Decision

Use a single `Steward.Domain.Households.User` entity inheriting from `IdentityUser<Guid>`, with existing GUID v7 identifiers and household membership relationships preserved. The Identity stores dependency in Domain is a narrow exception to its framework-independent design. Keep credential management in ASP.NET Core Identity and route user creation, password changes and account security through its managers, not direct repository writes.

Use OpenIddict alongside Identity for OAuth 2.0/OpenID Connect protocol handling, client registration, token issuance, validation and token/authorization storage. Both frameworks use the existing PostgreSQL database and `StewardDbContext`, based on `IdentityUserContext<User, Guid>`. No second user table, context, authentication service or bespoke JWT issuer is required.

Financial API endpoints accept bearer authentication, not interactive login cookies. A cookie may be used only for the authorization server's interactive session, with appropriate CSRF protection. Initially target Authorization Code with PKCE and refresh tokens for first-party clients. Do not enable password or implicit grants. Configure explicit clients, redirect URIs, scopes, issuers and audiences. Token format and encryption details should be configured to meet actual consumer requirements; OAuth/OIDC does not require clients to parse access tokens.

Household roles remain on `HouseholdMember` and are resolved against current persisted membership, never inferred from global Identity roles or stale token claims. Initially implement Owner and Member as specified in the business domain. Viewer and system-wide administration are deferred. Preserve tenant isolation, route-based household authorization, write validation and household-aware relationships from ADR 0003. Invite-only registration remains the production policy; local provisioning may be used during development without exposing anonymous production registration.

ADR 0004's scoped programmatic identities and edge-control considerations remain applicable pending a separate MCP design. OpenIddict makes standardized machine/client flows possible but does not automatically authorize an agent to access a household.

## Alternatives considered

- Separate domain and Identity user records: cleaner framework separation, but additional synchronization and lifecycle complexity.
- Native Identity opaque bearer tokens: simpler initial setup, but less protocol interoperability.
- Self-issued JWTs: standard token format, but custom issuance and security lifecycle maintenance.
- External identity provider: deferred to avoid a new external dependency.

## Consequences

OpenIddict adds framework-managed application, authorization, scope and token records, configuration and application-owned login/consent integration. Identity remains responsible for credentials; neither framework replaces Steward's household authorization.

Before production, require HTTPS, exact redirect URI validation, PKCE, least-privilege scopes, appropriate access/refresh token lifetimes and revocation policy, persistent signing/encryption credentials and Data Protection keys where applicable, secure browser token handling, and rate limiting/account lockout. Never log credentials or tokens. Development-only certificates and provisioning must not be enabled in production.

Test authentication, token validation, unauthorized requests, cross-household reads and writes, and account lifecycle behavior. Keep security-sensitive framework versions patched and centrally managed. Document any additional client flows separately when required.

## Implementation status

The initial implementation sequence below is represented in the current code and migrations:
Identity-backed User persistence, administrative provisioning, OpenIddict server and validation,
interactive authorization with PKCE and refresh tokens, protected household endpoints, and production
certificate, issuer and persistent encrypted Data Protection configuration. Automated tests cover
OAuth lifecycle and household authorization. The operations guide and technical-debt register record
the production acceptance testing and outstanding operational limitations.

Only Owner and Member household roles are implemented. The current household authorization mechanism
uses explicit membership-scoped queries and service-level membership and role checks; generalized
tenant contexts, EF query filters and centralized write enforcement from ADR 0003 are not implemented.
There is no public registration endpoint, consistent with the invite-only registration policy.
Invitation workflows, additional account and session lifecycle functionality, durable security
auditing and programmatic/MCP authentication remain unimplemented or deferred. Account lockout is
configured, but authentication rate limiting and broader lifecycle enhancements remain outstanding.
See `ARCHITECTURE.md` and `docs/technical-debt.md` for current implementation boundaries and limitations.

## Implementation sequence

1. Integrate Identity user persistence and migrate the existing schema.
2. Replace provisional direct user creation with Identity-managed provisioning.
3. Integrate OpenIddict storage, server and validation; configure first-party clients.
4. Implement interactive authentication and authorization-code flow with PKCE.
5. Protect household endpoints and verify authentication and tenant isolation.
6. Configure production credentials and deployment security before public exposure.

## References

- https://documentation.openiddict.com/guides/getting-started/creating-your-own-server-instance.html
- https://documentation.openiddict.com/integrations/aspnet-core
- https://learn.microsoft.com/aspnet/core/security/authentication/customize-identity-model
