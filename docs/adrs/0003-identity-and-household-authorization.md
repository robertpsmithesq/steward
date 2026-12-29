# ADR 0003: Identity and household authorization

- Status: Accepted
- Date: 2026-12-17

## Context

The application serves humans and programmatic clients, and must isolate multiple households inside one database. Shared reference data needs system-wide administration without conferring blanket access to private financial data.

## Decision

Use ASP.NET Core Identity, cookie-based human sessions, invite-only registration, built-in authorization policies and system roles (SystemAdmin/User). Household roles are Owner/Member/Viewer on membership. Resolve the tenant explicitly from the route after authorization. Use request-scoped context, EF query filters, write validation and household-aware relationships. Agent permissions are explicit and household-scoped.

## Consequences

A single database is operationally simple but requires security tests covering reads, writes, associations and filter bypass. System roles and household roles remain separate. External identity providers and PostgreSQL RLS are deferred.
