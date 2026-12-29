# ADR 0005: Hybrid entity identifiers

- Status: Accepted
- Date: 2026-12-17

## Context

UUIDs are convenient for globally significant identities, but repeated UUIDs make everyday financial API use and agent interactions cumbersome. Integer keys are suitable for household-owned rows.

## Decision

Use UUID v7 for system-level entities such as users, households, institutions and agent credentials; use database-generated long (bigint) identifiers for household-owned entities by default. Integer IDs are unique within their table, not independently sequenced by household. Enforce tenant ownership separately from key identity.

## Consequences

The mixed approach is easier for human and agent interactions while supporting globally unique high-level identifiers. Cross-database import/export may require remapping integer keys. Define the external JSON representation with JavaScript safe-integer limits in mind before finalizing web contracts.
