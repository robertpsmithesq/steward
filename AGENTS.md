
# Agent Instructions — Steward

## Mission

Steward is a domain-first personal financial management
application.

Prioritize financial correctness, security, maintainability,
explicit business rules and architectural consistency.

Implement the requested functionality without unnecessarily
expanding scope or introducing speculative abstractions.

## Context and Source of Truth

Consult relevant resources before implementation:

- `ARCHITECTURE.md`: architectural decisions and boundaries.
- `docs/domains/`: business definitions and invariants.
- `docs/adrs/`: rationale for significant technical decisions.
- `docs/development/`: established implementation conventions.
- `docs/operations/`: production operating procedures.
- `docs/technical-debt.md`: intentionally deferred functionality.
- `.agents/skills/`: repeatable development procedures.

Load only the context relevant to the current task.

Source code and tests describe implemented behavior.
Domain specifications define intended business behavior.

If documentation, implementation and requirements conflict,
identify the discrepancy. Do not silently redefine business
rules or override established architectural decisions.

Household & Identity is the established reference domain.

Inspect its relevant implementation and tests before
introducing new domain or architectural patterns.

## Scope and Autonomy

Agents may independently:

- Inspect source code, documentation and Git history.
- Implement requested functionality.
- Write and execute automated tests.
- Perform scoped refactoring.
- Generate and inspect EF migrations.
- Apply migrations to verified isolated local databases.
- Create task-specific branches and isolated worktrees.

Obtain maintainer approval before:

- Changing business definitions or financial invariants.
- Making significant architectural changes.
- Introducing significant dependencies or frameworks.
- Expanding the requested scope.
- Performing destructive database operations.
- Changing authentication or authorization boundaries.
- Modifying production infrastructure or credentials.

Do not access production financial data or credentials
unless explicitly authorized for an operational task.

Do not implement deferred functionality opportunistically.

When ordinary implementation details are unspecified,
follow existing conventions and make the smallest reasonable
decision. Report material assumptions.

Ask for clarification when unresolved business, architectural
or security decisions prevent correct implementation.

## Architectural Boundaries

Steward uses one domain-first .NET API across four
architectural layers:

- Domain
- Application
- Infrastructure
- API

All authoritative financial logic and persistence belong
within this application.

Future MCP and web applications interact through its HTTP API.

Domains own their models, repositories and business rules.
Do not access another domain's internal implementation.

Coordinate cross-domain operations in Application through
explicit service contracts.

Domain models enforce business invariants.

Application services orchestrate use cases, authorization
and transaction boundaries.

Repositories own persistence queries. Do not expose
IQueryable, independently commit changes or introduce
generic repository abstractions.

Controllers own HTTP concerns, request mapping and response
mapping. Do not implement business logic in controllers.

Use explicit DTOs and EF Fluent API configurations.

Do not introduce frameworks, abstractions or infrastructure
solely for architectural completeness.

## Financial Correctness

Preserve accounting invariants and domain lifecycle rules.

Use decimal for financial values, with precision and rounding
defined by the applicable domain specification.

Never use binary floating-point arithmetic for monetary
values.

Do not invent accounting classifications, balance semantics,
currency behavior or financial calculations.

Do not modify posted accounting records contrary to the
domain's correction and reversal rules.

Treat financial integrity and transaction atomicity as
correctness requirements, not optional enhancements.

## Authorization and Tenancy

Resolve the authenticated actor and authorized household
before performing household-scoped operations.

Never trust a client-supplied household identifier without
establishing authorization.

Enforce authorization for reads and writes.

Prevent cross-household relationships and data leakage.

Follow established API authorization behavior and structured
error conventions.

Do not bypass authorization or weaken tenant isolation to
simplify implementation or testing.

System-level permissions do not automatically grant access
to every household's financial information.

## Implementation Conventions

Follow the existing project structure and dependency
direction.

Use:

- File-scoped namespaces.
- Nullable reference types.
- Explicit access modifiers.
- Private field naming consistent with `.editorconfig`.
- Explicit DTO mapping.
- Built-in dependency injection.
- Async I/O and cancellation tokens.
- UTC timestamps for system events.
- Established UUID and integer identifier conventions.

Keep lines near or below 120 characters.

Manage NuGet package versions centrally.

Do not reformat unrelated files or introduce unnecessary
dependencies.

Extract shared abstractions only when concrete requirements
justify them.

## Database and Migrations

Use the existing StewardDbContext and PostgreSQL database.

Generate, inspect and commit EF migrations explicitly.

Never modify previously deployed migrations to repair
migration history.

Verify database changes against isolated local PostgreSQL.

Preserve database constraints, transactional integrity,
tenant isolation and appropriate concurrency protection.

Application startup must not execute production migrations.

Do not execute production migrations, reset databases or
modify production infrastructure directly.

Production migration execution belongs to the reviewed
deployment pipeline.

## Local Development

Use the pinned .NET SDK, local tool manifest and existing
repository scripts.

Run local development services using Docker Compose where
appropriate.

Before performing database work in concurrent worktrees,
establish isolated Compose project names, volumes, ports
and local configuration.

Do not stop, reset or delete another worktree's resources.

Do not discard unrelated working-tree changes.

## Security and Sensitive Data

Steward's repository is public.

Never commit:

- Production credentials or authentication tokens.
- Private keys or certificate bundles.
- Database exports containing real data.
- Real financial transactions or personal information.
- Production logs containing sensitive information.

Use synthetic test fixtures and disposable local credentials.

Do not expose secrets in command output, documentation,
commit messages or pull request descriptions.

Do not disable security auditing, analyzers, authorization
checks or other safeguards merely to pass verification.

## Testing and Verification

Add or update tests appropriate to the changed behavior.

Prioritize:

- Domain invariants.
- Financial precision and correctness.
- Application use cases.
- Tenant isolation and authorization.
- Database constraints and persistence behavior.
- Concurrency and transaction atomicity.
- HTTP contracts.

Use established test frameworks and fixtures.

Do not weaken existing assertions to make failing tests pass.

Run focused checks during implementation.

Before declaring a change ready for review, run:

    ./scripts/verify.sh

Restore required dependencies and tools as documented.

Report failed or unrun checks explicitly.

Never claim verification succeeded when it was not performed.

For documentation-only changes, documentation accuracy and
diff verification are sufficient for local verification.
Required CI checks remain unchanged.

When execution environment restrictions prevent verification,
request authorized execution outside the sandbox where supported.

For sandbox-restricted MSBuild execution, a single-node
incremental build may be used as a partial compilation check:

    dotnet build --no-restore -m:1

This does not replace full verification.

Do not modify repository tooling, weaken security controls
or change host permissions to accommodate sandbox restrictions.

Explicitly report all verification limitations.

## Git and Pull Requests

Use short-lived branches targeting main.

Use meaningful Conventional Commits.

Preserve individual commits and logical commit boundaries.

Never squash commits or use squash merging.

Do not rebase published branches or force-push.

Commit, push and create pull requests only when authorized
by the task or maintainer.

Apply appropriate release and categorization labels to PRs.

Never merge a pull request autonomously.

The maintainer reviews and merges changes using merge commits.

Successful merges into main initiate the automated production
deployment and semantic release pipeline.

Do not bypass that pipeline or deploy manually without
explicit authorization.

## Documentation

Update documentation when a change materially affects
architecture, business behavior or operating procedures.

Record significant architectural decisions in ADRs.

Do not duplicate implementation details in Markdown.

Do not rewrite domain specifications merely to match an
implementation that violates them.

Create reusable skills only when a repeatable procedure
warrants one.

Put project management files, such as plans, checklists and
handoffs, in `.project/`. Never create them in the repository
root or any other directory.

## Completion

When reporting completion, summarize:

1. Implemented functionality.
2. Material technical decisions and assumptions.
3. Tests and verification actually performed.
4. Known limitations and unresolved requirements.
5. Commit or pull request information, when applicable.

Do not conceal incomplete work or unrelated failures.

Stop at the requested task boundary.
