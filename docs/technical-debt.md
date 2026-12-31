# Technical Debt and Deferred Decisions

This document tracks known implementation limitations, deferred functionality and architectural decisions that require future attention.

Items listed here are not automatically in scope for unrelated development work.

## Production deployment requirements

| Item | Target |
|---|---|
| Production OpenIddict signing and encryption credentials | Deployment |
| Persistent ASP.NET Core Data Protection keys | Deployment |
| Reverse proxy and forwarded headers configuration | Deployment |
| Production OAuth client provisioning | Deployment |
| Database migration execution during deployment | Deployment |
| Production secrets management | Deployment |
| Authentication logging and sensitive-data review | Deployment |

These items must be addressed before exposing Steward to production users.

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

## Household management

- Household deletion and associated financial data lifecycle.
- Voluntary departure by ordinary members.
- User discovery and membership invitations.
- Expanded membership read models containing display names.
- Individual membership retrieval, if required by clients.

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
- Test production hosting, reverse proxy behavior and deployment configuration separately from in-process HTTP tests.

## API conventions

- Evaluate string-based enum serialization.
- Reconcile request validation and domain normalization behavior for padded strings.
- Expand shared Problem Details conventions as additional domains are implemented.

## Scope management

Do not resolve deferred items opportunistically while implementing unrelated domains.

Address an item when it becomes a prerequisite, is explicitly scheduled, or materially affects the correctness or security of the current implementation.
