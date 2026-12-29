# ADR 0001: Modular monolith and monorepo

- Status: Accepted
- Date: 2026-12-17

## Context

Previous iterations demonstrated the value of a single authoritative financial API, but domain coupling became difficult to manage. Independent domain deployments would add complexity without solving a current operational problem.

## Decision

Use one domain-first .NET API application in a monorepo, with separately deployable MCP and web applications. All persistence and financial business rules live in the API. Use ordinary project references only for tests or other justified build boundaries, not one project per business domain.

## Consequences

Atomic operations and development remain simple. Domains are logical boundaries rather than compiler-enforced assemblies; use conventions, review and tests. Microservices and separate repositories remain options only if operational needs justify them.
