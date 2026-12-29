# ADR 0002: Domain boundaries and persistence layers

- Status: Accepted
- Date: 2026-12-17

## Context

Custom queries and oversized services made earlier implementations difficult to maintain. Cross-domain service calls risk circular dependencies, and exposing EF entities as API responses couples clients to persistence.

## Decision

Use domain-owned models, repositories, services, interfaces, controllers, DTOs and Fluent EF configurations. Introduce value objects as useful. Repositories own queries and do not expose IQueryable or commit independently; workflows coordinate domains through service contracts. Use a single EF context, PostgreSQL database and application schema with centralized migrations. The outermost operation owns commit/transaction coordination. Prefer scalar IDs and explicit foreign keys over cross-domain navigation properties.

## Consequences

Repositories intentionally add a layer over EF to isolate queries, not to create generic CRUD abstractions. Higher-level workflows permit atomic cross-domain operations. A shared context can technically reach all entities, so ownership is a review convention. No custom architecture enforcement, mediator or event bus initially.
