# Steward — Architecture

Status: Repository, application, persistence, Household & Identity and initial production deployment foundations implemented. Financial Accounts, Accounting and client applications are planned.

This document distinguishes implemented behavior from accepted future design and deferred functionality.
An architectural requirement is not evidence that its implementation exists.
Existing domain design documents remain the source of truth for business definitions and invariants;
source code and tests are authoritative for implemented behavior, and ADRs explain significant technical decisions.
Production configuration is described by the committed workflows, Railway IaC and operations guides;
live environment settings and operational acceptance checks require separate verification.

| Area | Implementation status |
| --- | --- |
| Repository and backend foundations | Implemented: four layers, shared persistence, tests, local tooling and CI |
| Household & Identity | Reference domain implemented, including membership administration and concurrency protection |
| Human authentication | Identity and OpenIddict foundation implemented; additional account and session workflows deferred |
| Generalized tenant enforcement and audit attribution | Accepted design, not implemented |
| Financial Accounts and Accounting | Domain specifications available; implementation planned |
| Production deployment | Initial automated deployment, pre-deployment migrations and semantic release pipeline implemented |
| MCP, ingestion and web | Planned; no implementation yet |

See `docs/technical-debt.md` for known limitations and intentionally deferred enhancements.

## 1. System architecture

Steward is a domain-first modular monolith in a monorepo designed to accommodate independently deployable client applications. The backend owns business logic, financial data and authorization. Do not split business domains into separate services or domain-specific .NET projects. The four architectural layer projects form one deployable API.

| Component | Technology | Responsibility |
| --- | --- | --- |
| API | ASP.NET Core / .NET 10, C#, EF Core 10, Npgsql | Business logic, persistence, HTTP API and authorization |
| Database | PostgreSQL 18 locally and in integration tests; Railway PostgreSQL in production | Authoritative financial and identity data |
| MCP | Python, FastMCP, uv (planned) | Expose API operations as agent tools |
| Web | React, Vite, pnpm (planned) | Human interaction with the API |

```mermaid
flowchart TD
    Human[Browser] --> API[ASP.NET Core API]
    Web[Future web app] -.-> API
    Agent[Grokbot / external agent] -.-> Edge[Cloudflare Access - planned]
    Edge -.-> MCP[Python MCP server - planned]
    MCP -.-> API
    API --> DB[(PostgreSQL)]
```

Solid arrows describe existing application boundaries; dashed arrows describe planned integrations.

The API is the only application that owns database access. Future MCP and web clients use the API;
neither duplicates domain logic. Household & Identity is implemented and serves as the reference for
the next planned domains, Financial Accounts and Accounting.
Add ingestion and other domains in accordance with the existing domain plan.
Do not scaffold empty services or implement future domains solely for architectural completeness.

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
      Steward.Infrastructure.Tests/
      Steward.Api.Tests/
    Steward.slnx
    Dockerfile
    global.json
    Directory.Build.props
    Directory.Packages.props
    .editorconfig
    dotnet-tools.json
  compose.yaml
  .env.example
  scripts/
  .github/workflows/
  .railway/
  docs/
    adrs/
    development/
    domains/
    operations/
    technical-debt.md
  .agents/skills/
  .editorconfig
  AGENTS.md
  ARCHITECTURE.md
  README.md
```

Future clients: `mcp/` and `ui/`. The existing workflows and Railway IaC support the production API.

| Project | Responsibility | Direct project references |
| --- | --- | --- |
| Steward.Domain | Entities, value objects and business invariants | None |
| Steward.Application | Use cases, service contracts and workflows | Domain |
| Steward.Infrastructure | Persistence, repository implementations and integrations | Application, Domain |
| Steward.Api | HTTP, configuration and composition root | Application, Infrastructure |

Organize each layer by business domain where useful. Repository contracts belong in the appropriate inner
layer; implementations and Fluent EF configurations belong in Infrastructure. Controllers and HTTP DTOs
belong at the API boundary. Domain behavior remains independent of persistence and DI.
The Identity-backed User entity is the narrow framework dependency exception documented in ADR 0009.
Application services orchestrate domain behavior rather than duplicate invariants.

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

Implemented: scoped `StewardDbContext`, Npgsql, local EF CLI manifest, explicit migrations, controllers,
Problem Details, native logging and health checks.
`/health` checks API liveness; `/health/ready` checks database connectivity, not migration state.
The committed migrations cover Household & Identity, Identity and OpenIddict storage, household concurrency
and Data Protection keys. Financial Accounts and Accounting tables are not implemented.

Runtime connection strings are passed from API configuration to Infrastructure registration.
The EF design-time factory reads `ConnectionStrings__DefaultConnection` from environment variables,
not native user secrets.
See `docs/development/database.md` for local migration commands and the production migration workflow.

Household & Identity establishes the persistence reference: application-owned `IUnitOfWork`, explicit
repository contracts, Fluent mappings and database constraints, plus optimistic concurrency on the
Household aggregate. See `docs/development/reference-domain.md`.

The following conventions apply to existing and future domains; financial-specific behavior must be
implemented against the applicable domain specification.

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

ASP.NET Core Identity and OpenIddict provide the implemented
authentication foundation.

Human authentication uses Authorization Code flow with PKCE.
The authorization server and resource API are hosted within
the same ASP.NET Core application.

Secure HTTP-only Identity cookies maintain the authorization
server's browser login session. API requests authenticate
using bearer access tokens, not browser session cookies.

OpenIddict issues short-lived access tokens and refresh tokens.
API authorization validates the authenticated subject, audience
and required scope.

Production signing and encryption credentials are explicitly
configured. ASP.NET Core Data Protection keys are persisted in
PostgreSQL and encrypted with a separate certificate.

Users and OAuth clients are provisioned through administrative
commands. Public registration, external identity providers,
full session management and MCP authentication remain deferred.

Household Owner and Member roles are implemented. Viewer,
system administrator and scoped programmatic credentials
remain planned functionality.

### Implemented household authorization

The household and current-user controllers explicitly require the `StewardApi` authorization policy,
which validates bearer authentication, the `steward_api` scope and a valid user subject.
Controllers obtain the actor ID from the authenticated principal, not from request input.
Household IDs in routes identify the requested resource, not permission to access it.

- Household lists use a repository query constrained by the actor's membership.
- For individual household and membership reads, the service loads the household and its memberships,
  then checks the actor's membership before returning protected data.
- Renaming households and adding, removing or changing the roles of members require current Owner membership.
- Inaccessible or unknown households return 404; authenticated members without required permissions
  receive 403. Unauthenticated requests receive 401 and expected state conflicts receive 409.
- Aggregate invariants, membership uniqueness and optimistic concurrency protect membership changes.
  Roles are evaluated against persisted memberships, rather than roles in access tokens.

The current implementation has explicit authorization in use cases and repository queries, not a
generalized request-scoped household context, global EF tenant query filters or centralized tenant
write interceptors. Future domains must not assume these mechanisms are available.
Tests cover authorized and rejected operations, isolation between households and membership changes
taking effect on subsequent requests.

### Accepted future authorization design

| Scope | Authorization design | Status |
| --- | --- | --- |
| System | `SystemAdmin`, `User`; shared reference data such as institutions is system-scoped | Planned roles and shared-reference permissions |
| Household | `Owner`, `Member`, `Viewer`, stored on household membership | Owner and Member implemented; Viewer planned |
| Programmatic | Explicit predefined permissions and household scope | Planned |

Owners manage household memberships and settings; in future financial domains, owners/members can
perform authorized financial writes and viewers are read-only. System admins do not automatically have
access to every household's financial records. Define sensitive administrative permissions explicitly.
Authenticate by default; explicitly allow only intended public endpoints.

Future household financial routes identify the tenant explicitly, e.g.
`/api/households/{householdId}/journal-entries/{id}`.
The accepted design in ADR 0003 calls for resolving the authenticated actor and verifying membership
or credential scope before establishing a request-scoped household context, applying tenant filters
to household-owned EF queries, validating inserts and updates, and preventing cross-household
associations. Generalized tenant context, filters and write enforcement remain unimplemented.
Restrict filter bypass to narrowly defined, reviewed operations.
Tenant filters alone are not authorization; each use case must enforce authorization.
System-scoped resources and membership discovery require explicit authorization paths.
PostgreSQL row-level security is deferred.

### Planned agent and MCP authentication

The accepted agent authentication design uses scoped, revocable API keys; store only hashes of high-entropy tokens and associated metadata. Keep keys out of logs, tool output and repository history. Cloudflare Access service credentials are the preferred external MCP gate, subject to a real Grokbot compatibility test. Prevent direct-origin bypass (e.g. validate trusted Access tokens at the MCP origin or use a non-public origin). Bind each verified client to its permitted backend identity; never give all external clients an unrestricted backend credential. The API remains responsible for authorization. A direct scoped MCP bearer-token scheme is a fallback if the integration requires it. Do not pass an MCP OAuth token through to the API as a substitute for backend authorization.

### Auditing

Current Household & Identity entities populate creation timestamps in their constructors. Generalized
actor attribution, automatic audit field population and durable security audit records are not implemented.

The accepted auditing design (ADR 0006) calls for an `IAuditableEntity` convention and a centralized EF `SaveChangesInterceptor` for `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` where applicable. Capture actor type/identity consistently for users, agents and jobs. Record sensitive security operations explicitly in durable, access-controlled audit records; operational logs alone are not a durable audit trail. Avoid raw SQL/bulk mutations that bypass these controls unless deliberately handled. Full revision history (e.g. Audit.NET) is deferred. Preserve accounting immutability/reversal rules independently of auditing.

## 5. Engineering practices

- Use `global.json`, `Directory.Packages.props`, `Directory.Build.props`, and a local .NET tool manifest (including `dotnet-ef`). Pin compatible dependency/tool versions and keep app-specific dependency ecosystems independent. No monorepo orchestration framework is needed.
- Use a small `.editorconfig`, `dotnet format`, built-in .NET analyzers, nullable reference types, and standard compilation. Favor file-scoped namespaces, constructor injection, explicit DTO mapping, one primary type per file, `Async` suffixes and cancellation tokens for I/O. Keep lines within 120 characters as a convention, not a guaranteed formatter check. Avoid additional analyzers until needed.
- Use xUnit v3 with Microsoft.Testing.Platform for automated tests and NSubstitute for Application unit tests.
  Infrastructure and API integration tests use disposable PostgreSQL 18 databases through Testcontainers;
  API tests use `WebApplicationFactory`. Apply actual migrations and isolate test data from development
  databases. Prioritize financial invariants, tenant isolation, authorization, repository queries,
  database constraints and workflow rollback. Formal coverage gates and architectural testing frameworks
  remain deferred. See `docs/development/testing.md`.
- Run the API natively with the pinned host .NET SDK or in Docker Compose. Local PostgreSQL uses Compose
  and defaults to host loopback port 5433. Colima is an optional local Docker runtime. Native API secrets
  use .NET user secrets; design-time EF uses the explicit connection environment variable.
  Containerized development and worktree initialization scripts support distinct Compose project names,
  volumes, ports and local configuration. Use them for concurrent database worktrees.
  Hot reload is not configured. See `docs/development/local-development.md` and
  `docs/development/database.md`.
- Use trunk-based development: short-lived feature branches and PRs targeting protected `main`.
  Use meaningful Conventional Commits, preserve individual commits and use merge commits for PRs.
  CI restores dependencies, verifies formatting, builds and runs tests; PR dependency review is configured.
  Run `./scripts/verify.sh` before declaring changes ready for review.
- Keep context concise: root `AGENTS.md`, root `ARCHITECTURE.md`, `docs/adrs/`, and organically developed `.agents/skills/`. Add per-app instructions only when needed, never a routine file per domain. Maintain existing business specifications as useful; do not mirror implementation details in docs or require documentation-only churn in ordinary PRs.

## 6. Infrastructure and deployment

Railway Pro hosts the production API and PostgreSQL database.
Local development uses native .NET or Docker Compose.
There is no permanent staging environment.

Production PostgreSQL communicates with the API through
Railway's private network and is not publicly exposed.

GitHub Actions verifies changes, builds private GHCR images
and deploys successful main revisions using immutable image
digests through Railway's GraphQL API. The publish pipeline verifies the deployment and public HTTPS
readiness before publishing a semantic GitHub release for the deployed revision, unless that revision
already has a semantic version tag. When publishing a release, the workflow verifies that the new tag
matches the revision.

Railway IaC manages persistent infrastructure. GitHub Actions
owns the deployed API image reference. Railway manages
production variables and private registry credentials.

The API Dockerfile packages an EF migration bundle at `/app/steward-migrate`; Railway IaC configures
that command for the pre-deployment stage. Application startup does not execute migrations.
The deployment pipeline, not agents or routine application startup, owns production migration execution.

Railway verifies readiness before activating deployments.
GitHub Actions verifies the specific deployment status and
public HTTPS readiness.

Production OpenIddict credentials are explicitly configured.
ASP.NET Core Data Protection keys persist in PostgreSQL and
are encrypted with a separate production certificate.

Railway terminates HTTPS. The API processes forwarded scheme
headers and validates the configured production issuer.

Railway IaC configures daily, weekly and monthly database volume backups. Database restore
testing, certificate rotation and dedicated external monitoring remain outstanding operational
requirements; separate migration and application runtime database credentials also remain outstanding.
See `docs/technical-debt.md` for the existing list of deferred operational work.

Cloudflare integration, MCP access protection, dedicated
telemetry and additional production services remain deferred.

See:

- `docs/operations/deployment.md`
- `docs/operations/recovery.md`

## 7. Deferred by design

Microservices, distributed messaging, event sourcing, CQRS infrastructure, Redis, separate workers until needed, separate domain projects/DbContexts, PostgreSQL RLS, full audit history, custom analyzers, formal coverage gates, dedicated observability tooling, staging, and multi-region/high-availability infrastructure. Do not adopt them without a demonstrated problem and a reviewed decision.

The ADRs preserve the rationale for accepted decisions; consult later amending ADRs where applicable.
The implementation roadmap records progress against the original planning sequence.
Neither an accepted ADR nor a planned milestone implies that the corresponding functionality exists.
Domain specifications remain authoritative for business rules.
