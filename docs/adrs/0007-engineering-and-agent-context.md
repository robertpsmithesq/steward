# ADR 0007: Engineering quality and agent context

- Status: Accepted
- Date: 2026-12-17

## Context

Agent-assisted implementation benefits from concise, discoverable context, reproducible commands and strong tests. Duplicative documentation and extensive enforcement tooling create maintenance overhead.

## Decision

Use a root AGENTS.md, ARCHITECTURE.md, docs/adrs and organic .agents/skills; per-app instructions are optional later. Code and meaningful Conventional Commits capture implementation details. Use xUnit/NSubstitute for thorough unit tests, targeted real PostgreSQL integration tests through Compose, and WebApplicationFactory for HTTP tests. Use built-in .NET formatting/analyzers, nullable types and standard build checks. Adopt SDK/tool manifests, central package versions and Directory.Build.props. Use short-lived branches targeting protected main.

## Consequences

Agents have a compact set of stable instructions and meaningful history. Integration testing requires a dedicated database lifecycle but avoids Docker socket access from test containers. No mandatory coverage target, custom architecture analyzers or routine documentation churn. A 120-character line limit is a convention, not strictly enforced.
