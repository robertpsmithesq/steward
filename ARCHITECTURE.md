# Steward — Architecture

Status: Repository, application and persistence foundations implemented; business domains and production deployment planned.

This document distinguishes implemented foundations from accepted future design. Sections on identity, auditing, business domains and production deployment describe planned functionality unless explicitly stated otherwise. Existing domain design documents remain the source of truth for business definitions and invariants. Source code is authoritative for implemented behavior; ADRs explain significant technical decisions.

## 1. System architecture

Steward is a domain-first modular monolith with independently deployable client applications in one repository. The backend owns business logic, financial data and authorization. Do not split business domains into separate services or domain-specific .NET projects. The four architectural layer projects form one deployable API.

| Component | Technology | Responsibility |
| --- | --- | --- |
| API | ASP.NET Core / .NET 10, C#, EF Core 10, Npgsql | Business logic, persistence, HTTP API and authorization |
| Database | PostgreSQL 18 locally; production support to be verified | Authoritative financial and identity data |
| MCP | Python, FastMCP, uv (when needed) | Expose API operations as agent tools |
| Web | React, Vite, pnpm (planned) | Human interaction with the API |

```mermaid
flowchart TD
    Human[Browser / future web app] --> API[ASP.NET Core API]
    Agent[Grokbot / external agent] --> Edge[Cloudflare Access]
    Edge --> MCP[Python MCP server]
    MCP --> API
    API --> DB[(PostgreSQL)]
```

The API is the only application that reads or writes the database. MCP and web clients use the API; neither duplicates domain logic. Initially implement Household & Identity, Financial Accounts and Accounting. Add ingestion and other domains in accordance with the existing domain plan. Do not scaffold empty services or implement future domains solely for architectural completeness.

## 2. Repository and backend organization

Implemented repository layout (directories for future clients, ADRs and skills are introduced as needed):

```text
steward/
  api/
    src/
      Steward.Api/
      Steward.Application/
      Steward.Domain/
      Steward.Infrastructure/
    tests/
      Steward.Domain.Tests/
      Steward.Application.Tests/
    Steward.slnx
    global.json
    Directory.Build.props
    Directory.Packages.props
    .editorconfig
    .config/dotnet-tools.json
  compose.yaml
  docs/
    adrs/
    development/database.md
  .agents/skills/
  .editorconfig
  AGENTS.md
  ARCHITECTURE.md
  README.md
```

Future clients: `mcp/` and `ui/`. Future infrastructure: `.github/workflows/` and `.railway/`.

| Project | Responsibility | Direct project references |
| --- | --- | --- |
| Steward.Domain | Entities, value objects and business invariants | None |
| Steward.Application | Use cases, service contracts and workflows | Domain |
| Steward.Infrastructure | Persistence, repository implementations and integrations | Application, Domain |
| Steward.Api | HTTP, configuration and composition root | Application, Infrastructure |

Organize each layer by business domain where useful. Repository contracts belong in the appropriate inner layer; implementations and Fluent EF configurations belong in Infrastructure. Controllers and HTTP DTOs belong at the API boundary. Domain behavior remains independent of persistence and DI. Application services orchestrate domain behavior rather than duplicate invariants.

| Component | Responsibility |
| --- | --- |
| Models | Entity state, relationships and simple invariants; no I/O |
| Value objects | Immutable domain values where useful; no identity |
| Repositories | Domain-owned EF queries, persistence and query optimization |
| Interfaces | Explicit contracts for repositories, workflow-facing services and external integrations |
| Services | Cohesive domain operations, business rules and validation |
| Workflows | Higher-level orchestration of multiple domains, through service contracts |
| Controllers | HTTP concerns, request validation, authorization and response mapping |
| DTOs | Explicit request and response contracts, distinct from entities |
| Configurations | EF Fluent API mappings, constraints, indexes and relationships |

Use ordinary classes, built-in dependency injection and traditional ASP.NET Core controllers. Interfaces are not mandatory for every class. Avoid generic repositories, generic base services, automatic mapping frameworks, mediators and workflow frameworks unless justified later.

### Dependency boundaries

- A domain owns its entities, repositories, business rules and writes. Other domains must not access those internals.
- Controllers invoke a domain service for single-domain operations or a workflow for multi-domain operations. Workflows call service contracts; they do not query EF or repositories directly for business data.
- Repositories return explicit results, entities or projections, not `IQueryable` that leaks query construction. Services do not construct custom EF queries.
- Cross-domain coordination belongs above domains, not in reciprocal service dependencies. Prefer IDs and explicit contract values over passing foreign entities; do not introduce cross-domain navigation properties by default.
- `Shared/` is for genuinely domain-neutral primitives, not a catch-all for shared business logic. `Infrastructure/` hosts cross-cutting technical concerns and the shared context.

Layer references enforce dependency direction; business-domain ownership remains a convention enforced by reviews, agent instructions and tests. Custom analyzers and architecture-test frameworks are deferred.

## 3. Persistence and API conventions

Implemented: scoped `StewardDbContext`, Npgsql, local EF CLI manifest, manual migration workflow, controllers, Problem Details, native logging and health checks. `/health` checks API liveness; `/health/ready` checks database connectivity, not migration state. No business tables or migrations exist yet. Connection strings are passed from the API configuration to Infrastructure registration. See `docs/development/database.md` for commands.

Use one PostgreSQL database, one application schema, one scoped `StewardDbContext` and a centralized EF migration history, including Identity tables. Keep entity configuration classes in Infrastructure, organized by domain as useful, using `IEntityTypeConfiguration<T>`; discover them centrally through `ApplyConfigurationsFromAssembly`. Prefer Fluent configuration over persistence attributes on models. DTO validation attributes are acceptable.

- System-level entities (e.g. User, Household, Institution and agent credential) use UUID v7 (`Guid`, PostgreSQL `uuid`). Household-owned entities generally use database-generated `long` (`bigint`) IDs, unique table-wide rather than per household. Use UUIDs for exceptions only when justified. IDs do not grant access. Decide JSON handling of large integer IDs before publishing the frontend contract; JavaScript has limited safe integer precision.
- Store monetary amounts as `decimal` / PostgreSQL `numeric` with explicitly configured precision and scale appropriate to each domain. Do not use binary floating point for financial amounts. Currency, rounding and accounting dates follow domain rules. Use UTC instants for audit/system timestamps and `DateOnly` where the business value is a calendar date.
- Define cross-domain foreign keys where useful for integrity, with scalar IDs rather than foreign entity navigations. Household-owned relationships must prevent cross-household references (e.g. tenant-aware composite foreign keys where appropriate). Specify deletion behavior and required constraints explicitly.
- Repositories do not independently commit. The outermost application operation owns the unit of work: a single-domain operation or cross-domain workflow commits once, or uses an explicit transaction when multiple saves must be atomic. Controllers can delegate commit coordination but do not implement business transactions directly. Keep orchestration free of direct entity queries; use the shared context's transaction/commit capability or a minimal abstraction if warranted.
- Maintain explicit request and response DTOs; use records where useful and manual mapping. Do not expose tracked EF entities directly over HTTP. Use input validation at the API boundary, domain invariants within models/services, and database constraints as defense in depth.
- Use centralized exception handling and standardized HTTP Problem Details; do not leak exception internals. Publish native OpenAPI and Scalar in Development for client and agent integration; production documentation exposure is deferred. Use asynchronous database I/O, cancellation tokens, and consistent HTTP semantics.
- Generate, review and commit EF migrations explicitly. Never edit already applied production migrations to repair history. Keep deployments backward-compatible where practical; image rollback does not roll back a migration.

Exact precision/rounding, concurrency strategy, and operation-specific transaction behavior must be decided against the domain requirements during implementation; do not silently invent them.

## 4. Identity, authorization and tenancy

Use ASP.NET Core Identity in the existing database for users, with secure HTTP-only browser cookies, CSRF protection, invite-only registration, explicit CORS where required, HTTPS outside local development, and built-in policy-based authorization. Prefer a same-origin web/API deployment when the web app exists. External identity providers and full MCP OAuth are deferred.

| Scope | Authorization |
| --- | --- |
| System | `SystemAdmin`, `User`; shared reference data such as institutions is system-scoped |
| Household | `Owner`, `Member`, `Viewer`, stored on household membership |
| Programmatic | Explicit predefined permissions and household scope |

Owners manage household memberships and settings; owners/members can perform authorized financial writes; viewers are read-only. System admins do not automatically have access to every household's financial records. Define sensitive administrative permissions explicitly. Authenticate by default; explicitly allow only intended public endpoints.

Household routes identify the tenant explicitly, e.g. `/api/households/{householdId}/journal-entries/{id}`. Resolve the authenticated actor and verify its membership or credential scope before establishing a request-scoped household context. Apply tenant filters to household-owned EF queries, validate inserts and updates, and prevent cross-household associations. Restrict filter bypass to narrowly defined, reviewed operations. Tenant filters alone are not authorization. System-scoped resources and membership discovery require explicit authorization paths. PostgreSQL row-level security is deferred.

Agents authenticate to the API with scoped, revocable API keys; store only hashes of high-entropy tokens and associated metadata. Keep keys out of logs, tool output and repository history. Cloudflare Access service credentials are the preferred external MCP gate, subject to a real Grokbot compatibility test. Prevent direct-origin bypass (e.g. validate trusted Access tokens at the MCP origin or use a non-public origin). Bind each verified client to its permitted backend identity; never give all external clients an unrestricted backend credential. The API remains responsible for authorization. A direct scoped MCP bearer-token scheme is a fallback if the integration requires it. Do not pass an MCP OAuth token through to the API as a substitute for backend authorization.

### Auditing

Introduce an `IAuditableEntity` convention and a centralized EF `SaveChangesInterceptor` for `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` where applicable. Capture actor type/identity consistently for users, agents and jobs. Record sensitive security operations explicitly in durable, access-controlled audit records; operational logs alone are not a durable audit trail. Avoid raw SQL/bulk mutations that bypass these controls unless deliberately handled. Full revision history (e.g. Audit.NET) is deferred. Preserve accounting immutability/reversal rules independently of auditing.

## 5. Engineering practices

- Use `global.json`, `Directory.Packages.props`, `Directory.Build.props`, and a local .NET tool manifest (including `dotnet-ef`). Pin compatible dependency/tool versions and keep app-specific dependency ecosystems independent. No monorepo orchestration framework is needed.
- Use a small `.editorconfig`, `dotnet format`, built-in .NET analyzers, nullable reference types, and standard compilation. Favor file-scoped namespaces, constructor injection, explicit DTO mapping, one primary type per file, `Async` suffixes and cancellation tokens for I/O. Keep lines within 120 characters as a convention, not a guaranteed formatter check. Avoid additional analyzers until needed.
- Use xUnit v3 for thorough unit tests (NSubstitute deferred until needed) of domain behavior and service logic. Use targeted integration tests with real PostgreSQL provisioned through Docker Compose and `WebApplicationFactory` for HTTP-level tests. Apply actual migrations; isolate test data and test database lifecycle. Prioritize financial invariants, tenant isolation, authorization, repository queries, database constraints and workflow rollback. No arbitrary coverage threshold, Testcontainers or architectural testing framework initially.
- Run the API and tests with the pinned host .NET SDK; run PostgreSQL 18 through Docker Compose. Colima is an optional local Docker runtime. The database publishes host loopback port 5433 to container port 5432. Local API secrets use .NET user secrets. Worktree-specific database isolation and full API containerization are deferred; establish distinct Compose project names, volumes, ports and configuration before concurrent database worktrees. See `docs/development/database.md`.
- Use trunk-based development: short-lived feature branches and PRs targeting protected `main`. Use meaningful Conventional Commits with explanatory bodies for substantial changes. CI checks builds, formatting, static analysis and tests once introduced.
- Keep context concise: root `AGENTS.md`, root `ARCHITECTURE.md`, `docs/adrs/`, and organically developed `.agents/skills/`. Add per-app instructions only when needed, never a routine file per domain. Maintain existing business specifications as useful; do not mirror implementation details in docs or require documentation-only churn in ordinary PRs.

## 6. Infrastructure and deployment

Railway is the production host; local Docker Compose is the only other persistent environment. There is no permanent staging environment. Use separate disposable worktree/test environments to test schema changes. A sandbox household is not equivalent to a separate environment.

- Provision the API and PostgreSQL initially; add MCP and web services when needed. Use private Railway networking between services; do not publicly expose PostgreSQL. Keep configuration in environment variables, local .NET user secrets, and Railway secrets in production. Commit example variable names without secret values. Use least-privilege runtime credentials; separate migration credentials where practical.
- Use Railway native IaC in `.railway/railway.ts`, with reviewed plans for infrastructure changes. Keep secrets out of IaC. Avoid two independent writers to service image references: establish how release tags/digests are represented in or coordinated with IaC before automating deployment.
- Use GitHub Actions for PR CI and production image builds; publish private images to GHCR, tagged by commit SHA (prefer digest-pinned deployment). Railway Pro is required for private registry pulls. Upgrade before enabling this deployment path. Prefer explicitly approved production releases initially; exact workflow mechanics are implementation decisions. Do not deploy from both automatic Git integration and the GHCR release workflow.
- Use multi-stage Dockerfiles with production runtime images. Execute EF migrations in the Railway pre-deploy step, not API startup. The image must contain the tools or migration executable required to run the command. Serialize migration/deployment operations, stop on migration failure, and use readiness checks before traffic switches. Review destructive schema changes and take a backup first.
- Use Cloudflare for DNS and MCP access protection. Validate origin protection and end-to-end HTTPS. Persist ASP.NET Core Data Protection keys across deployments and protect them from unauthorized access; choose the Railway-compatible storage mechanism when provisioning.
- Use native `ILogger<T>` structured logging (single-line JSON to stdout in production), correlation IDs propagated across MCP/API calls, and built-in health endpoints `/health` and `/health/ready`. Readiness checks database connectivity. Configure Railway deployment health checks; do not assume they provide ongoing uptime monitoring. Use Railway's logs, resource metrics, deployment notifications and spending controls where available. Avoid logging secrets or raw financial payloads.
- Enable Railway-native scheduled PostgreSQL volume backups and verify a restore before relying on production data. Formal recovery targets, off-site backups, dedicated telemetry stacks, high availability and AWS migration are deferred.

Provider references (verified 2026-12-17): [Railway IaC](https://docs.railway.com/infrastructure-as-code/reference), [private registries](https://docs.railway.com/builds/private-registries), [pre-deploy commands](https://docs.railway.com/deployments/pre-deploy-command), [healthchecks](https://docs.railway.com/deployments/healthchecks), [backups](https://docs.railway.com/volumes/backups), [logs](https://docs.railway.com/observability/logs).

## 7. Deferred by design

Microservices, distributed messaging, event sourcing, CQRS infrastructure, Redis, separate workers until needed, separate domain projects/DbContexts, PostgreSQL RLS, full audit history, custom analyzers, formal coverage gates, dedicated observability tooling, staging, and multi-region/high-availability infrastructure. Do not adopt them without a demonstrated problem and a reviewed decision.

The original ADRs and implementation roadmap are historical planning material; reconcile their project layout and local development assumptions with this document before using them as current instructions. Domain specifications remain authoritative for business rules.
