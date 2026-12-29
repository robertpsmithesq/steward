# ADR 0006: Lightweight entity auditing

- Status: Accepted
- Date: 2026-12-17

## Context

Financial changes can originate from humans, external agents or automated processes. Actor attribution is important, but full PaperTrail-style revision history is not currently necessary.

## Decision

Implement in-house audit fields (CreatedAt/By, UpdatedAt/By) through a shared auditable-entity convention and EF SaveChangesInterceptor. Record actor type and identity consistently; explicitly log sensitive security operations in durable protected records. Preserve domain-specific accounting history through domain rules.

## Consequences

Basic fields are inexpensive and not equivalent to full revision history. Tracked EF saves are covered; bulk or raw operations need explicit handling. Audit.NET and comprehensive before/after history are deferred until there is a clear need.
