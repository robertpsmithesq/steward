# Technical Debt and Deferred Decisions

This document tracks known implementation limitations, deferred functionality and architectural decisions that require future attention.

Items listed here are not automatically in scope for unrelated development work.

## Production Operations

The initial production deployment prerequisites have been
implemented, including production OpenIddict credentials,
persistent encrypted Data Protection keys, reverse proxy
configuration, administrative OAuth provisioning, pre-deployment
migrations and automatic deployment verification.

Production authentication has passed manual acceptance testing.

Remaining operational limitations:

- Verify PostgreSQL backup restoration in an isolated environment.
- Establish certificate inventory and rotation procedures.
- Establish deployment credential expiration tracking.
- Separate database migration and application runtime credentials.
- Review production logging for sensitive-data exposure.
- Add ongoing external availability monitoring when warranted.
- Harden reverse proxy trust boundaries if private workloads
  become independently trusted or externally accessible.
- Evaluate a permanent custom authentication issuer before
  registering long-lived application clients.
- Add OAuth client removal and credential lifecycle management.
- Remove the production smoke-test client when no longer needed.
- Evaluate off-site backups and formal recovery objectives as
  production data becomes more important.

See `docs/operations/` for current operational procedures.

## Authentication and Identity

- Account provisioning and invitation workflows.
- Password reset and account recovery.
- Logout and session management.
- Refresh token revocation and replay testing.
- Access token expiration testing.
- Explicit consent for OAuth clients where appropriate.
- Token invalidation following security-sensitive account changes.
- Authentication rate limiting and abuse protection.
- Structured Identity validation errors instead of provisional exception handling.
- MCP sign-in: confirm whether the existing OAuth server replaces the API keys planned in ADR 0004.

## Household management

- Household deletion and associated financial data lifecycle.
- Voluntary departure by ordinary members.
- User discovery and membership invitations.
- Expanded membership read models containing display names.
- Individual membership retrieval, if required by clients.

## Financial Accounts

- Deletion of accounts added by mistake.

## Accounting

Resolve these before implementing the Accounting domain:

- Monetary precision and rounding.
- Whether corrections link to the entries they correct.
- Opening balances for accounts added after initial setup.
- Protection against duplicate submissions.
- Whether new households receive a default chart of accounts.

## Architecture

- Evaluate shared aggregate abstractions after additional domains establish concrete requirements.
- Reduce duplicated business-rule queries between Domain and Application where practical.
- Revisit persistence exception translation as additional database constraints are introduced.
- Consider client-side concurrency protection using ETags or explicit resource versions.
- Evaluate stronger database-level tenant isolation if application requirements justify it.

## Testing

- Extract shared test data helpers when additional domains introduce meaningful duplication.
- Introduce database reset infrastructure if unique test data is no longer sufficient.
- Expand concurrency tests to cover parallel transaction scheduling and deadlocks when warranted.
- Consider additional testing tools, such as mutation testing with Stryker.NET, to find gaps in domain tests.
  Accounting is a likely starting point.
- Test production hosting, reverse proxy behavior and deployment configuration separately from in-process HTTP tests.

## Development workflow

- Automatic Claude review of changes to business logic, persistence, authentication and API controllers.

## API conventions

- Evaluate string-based enum serialization.
- Reconcile request validation and domain normalization behavior for padded strings.
- Expand shared Problem Details conventions as additional domains are implemented.

## Scope management

Do not resolve deferred items opportunistically while implementing unrelated domains.

Address an item when it becomes a prerequisite, is explicitly scheduled, or materially affects the correctness or security of the current implementation.
