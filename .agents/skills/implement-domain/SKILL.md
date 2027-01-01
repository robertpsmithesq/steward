---
name: implement-domain
description: Implement a business domain or vertical feature within Steward's existing .NET architecture. Use when adding entities, business rules, persistence, application services or API endpoints.
---

# Implement Domain

## Required Context

Read:

- Root `AGENTS.md`.
- Relevant sections of `ARCHITECTURE.md`.
- The applicable specification in `docs/domains/`.
- `docs/development/reference-domain.md`.

Inspect the corresponding Household & Identity implementation.

Consult relevant ADRs and technical debt only where applicable.

## Procedure

### 1. Establish scope

Identify:

- Requested business behavior.
- Entities and aggregate boundaries.
- Domain invariants and lifecycle rules.
- Household ownership and authorization.
- Persistence and transaction requirements.
- Required API operations.
- Explicitly deferred functionality.

Do not invent missing business rules.

Resolve material specification conflicts before implementation.

### 2. Implement Domain

Implement entities, value objects and aggregate behavior.

Ensure constructors establish valid state and mutations
preserve invariants.

Write focused domain unit tests.

### 3. Implement persistence

Define repository contracts in the appropriate inner layer.

Implement persistence queries and EF Fluent configurations
in Infrastructure.

Enforce relevant database constraints, concurrency protection
and household relationship integrity.

Use the database-migration skill when the schema changes.

### 4. Implement Application

Implement use cases using explicit contracts and DTOs.

Establish actor and household authorization before accessing
protected resources.

Coordinate domain operations and unit-of-work boundaries.

Represent expected failures using established result types.

Write application unit tests.

### 5. Implement API

Expose only the HTTP operations required by the task.

Use existing authentication, authorization, request mapping
and Problem Details conventions.

Keep controllers thin.

### 6. Verify behavior

Add appropriate persistence and API integration tests.

Verify authorized behavior, rejected operations, tenant
isolation and final persisted state.

Use the verify-changes skill.

### 7. Review completion

Ensure the implementation satisfies the requested domain
requirements without opportunistically implementing deferred
features.

Update documentation only when business definitions,
architecture or operating procedures materially change.

Report unresolved requirements and assumptions.

## Guardrails

- Implement only the layers affected by the requested feature.
- Do not scaffold unused CRUD operations.
- Do not introduce generic repositories or service abstractions.
- Do not bypass aggregate behavior or authorization.
- Do not expand scope merely to complete an architectural pattern.
- Do not change domain specifications to accommodate incorrect code.
