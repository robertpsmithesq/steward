# Agent instructions — Steward

## Start here

- Read `ARCHITECTURE.md` before making architectural or cross-domain changes. Consult relevant existing domain specifications before implementing business behavior; locate them in `docs/domains/` or as directed by the maintainer. If a required specification is missing, do not invent domain rules.
- Inspect relevant source files, tests and Git history (`git log`, `git show`) before changing behavior. Read ADRs when a task touches their decisions, not indiscriminately. Use relevant skills from `.agents/skills/` when available.
- Work within the requested scope. The target architecture includes future components; their presence in documentation is not authorization to implement them.

## Non-negotiable boundaries

- One domain-first .NET API application across four architectural layer projects; all authoritative business logic and persistence live there. MCP/web use its HTTP API only.
- Domains own their models, repositories and business rules. No access to another domain's internals, no reciprocal domain-service dependencies. Coordinate cross-domain operations in Application using explicit service contracts.
- Repositories own EF queries and do not expose `IQueryable` or commit changes. Domain models and domain behavior own business invariants; application services orchestrate use cases. Workflows coordinate services and transaction boundaries, not custom queries. Controllers own HTTP concerns, not business rules. Use explicit DTOs and Fluent EF configurations.
- Preserve accounting invariants, financial precision, domain lifecycle rules and tenant boundaries. Do not mutate posted accounting data contrary to its reversal rules. Treat the domain specifications as authoritative.
- Resolve actor and authorized household before tenant-scoped operations. Never trust a client-supplied household ID without authorization, bypass tenant filters casually, or permit a cross-household relationship. Validate writes as well as reads. System administrator is not blanket access to household data.
- Do not add dependencies, frameworks, abstractions or infrastructure merely for consistency with an architectural pattern. Prefer simple existing patterns. Significant departures require maintainer agreement and an ADR.

## Implementation conventions

- Follow the four-layer dependency structure in `ARCHITECTURE.md` and organize by business domain within layers. Use built-in dependency injection and explicit registrations. Create interfaces where they define a useful contract, not for every class. Use `decimal` for financial amounts, UTC system timestamps and the hybrid ID convention in `ARCHITECTURE.md`.
- Use file-scoped namespaces, nullable reference types, explicit mapping, async I/O and cancellation tokens. Keep lines near or below 120 characters. Follow `.editorconfig` and established code style; don't reformat unrelated code.
- Keep migrations explicit and reviewed. Inspect generated changes and test migrations against isolated local PostgreSQL. Never run production migrations, reset databases, alter cloud resources or deploy without explicit authorization.
- Keep real secrets out of source, examples, logs, commits and output. Disposable local-only Compose credentials are permitted. Do not log financial payloads or credentials. Use synthetic fixtures. Preserve audit attribution for humans, agents and automated actors.
- Use documented scripts/Compose commands when available. Use the pinned host .NET SDK and local tool manifest; PostgreSQL runs in Compose. Before concurrent database worktrees, establish isolated Compose project names, database volumes, ports and configuration. Do not stop or delete another worktree's resources.

## Verification and workflow

- Add or update focused unit tests for changed business rules, and integration tests where behavior depends on PostgreSQL, security, HTTP or transaction atomicity. Prioritize financial correctness and cross-household isolation; no arbitrary coverage quota.
- Run the relevant formatting, build and test checks from `api/`: `dotnet tool restore`, `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build`, `dotnet test`. Manage exact NuGet versions centrally; do not disable security auditing or weaken analyzers merely to pass checks. Use repository scripts once available. Report any unrun or failed checks and why; never imply they passed if they did not run.
- Work on short-lived branches/worktrees targeting `main`. Do not commit, push, force-push, discard unrelated changes or merge/deploy without explicit permission. Use meaningful Conventional Commits (`feat(accounting): ...`, `fix(identity): ...`); explain non-obvious decisions in the commit body.
- Update `ARCHITECTURE.md` or an ADR only for meaningful architectural changes; update domain documentation only when business definitions/invariants change. Do not duplicate code or routine changes in Markdown. Add a reusable skill when a repeatable procedure warrants it, not by default.

When done, summarize the change, validation actually performed, and any limitations or unresolved decisions. Ask for clarification only when a missing business/security decision makes safe implementation impossible; otherwise make the smallest reasonable change and disclose assumptions.

## Reference Implementation

Household & Identity is the established reference domain.

Before implementing a new domain or introducing a new architectural pattern, inspect the corresponding Household & Identity implementation across Domain, Application, Infrastructure, API and their test projects.

Follow the conventions documented in:

- `ARCHITECTURE.md`
- `docs/development/reference-domain.md`
- `docs/development/testing.md`
- `docs/development/database.md`
- `docs/adrs/`

Consult `docs/technical-debt.md` for intentionally deferred functionality.

Preserve architectural boundaries, aggregate invariants, transaction integrity and household-level authorization.

Do not introduce new architectural abstractions, dependencies or cross-domain changes without a concrete requirement.

Do not weaken validation, authorization or test assertions merely to make a failing test pass.

Changes must pass formatting verification, compilation and the relevant automated test suite before completion.
