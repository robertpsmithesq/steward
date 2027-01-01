# Budget v3 — Implementation roadmap

Originally planned: 2026-12-17

Status: Repository and backend foundations, Household & Identity and the initial production
deployment pipeline are implemented. Financial Accounts, Accounting and subsequent domains are planned.

This is an execution sequence, not a replacement for the existing domain design documents. Treat those
specifications as authoritative for entities, operations and business invariants. Keep the first release
small; implement each phase only when its prerequisites are satisfied. No dates or effort estimates are
assumed.

Checked items reflect implementation in the repository or existing documented operational results.
Unchecked items retain the original requirements or identify unfinished portions; they do not authorize
additional work. Live GitHub and Railway settings, operational exercises and acceptance results cannot be
inferred from committed configuration alone. See `docs/technical-debt.md` for deferred work.

## 0. Repository foundation

Status: Core development foundation implemented; some original setup and acceptance items remain open.

- [x] Add the initial architecture documents and existing domain specs without rewriting them.
- [x] Scaffold the .NET 10 solution, one ASP.NET Core API project, and four unit and integration test projects.
- [x] Configure `global.json`, `Directory.Packages.props`, `Directory.Build.props`, the local
  `dotnet-ef` manifest and a lightweight `.editorconfig`.
- [x] Add API and PostgreSQL development containers, Compose configuration, ignored `.env` and a
  non-secret example; support independent worktree project names, volumes and ports.
- [ ] Bind mounts for source code and hot reload are not configured.
- [x] Add local setup, development, migration and verification scripts; document commands in
  `docs/development/local-development.md` and `docs/development/database.md`.
- [ ] Expand the minimal root README with verified setup commands.
- [x] Establish disposable PostgreSQL integration databases and a test runner; fixtures apply actual
  EF migrations independently of the development database.
- [x] Configure CI for PRs and main and establish Conventional Commits and merge-commit conventions.
  PR dependency review and Dependabot configuration exist.
- [ ] Confirm live main branch protection and required check settings if operational verification is needed.

Exit: a fresh checkout can build, start, format and test the API with Docker; two worktrees can run
without colliding. The configuration and tooling are implemented; a fresh-checkout and concurrent-worktree
acceptance exercise is not established by inspecting source alone.

## 1. Backend foundation and Household & Identity

Status: Reference domain and authentication foundation implemented; generalized tenant enforcement
and audit attribution remain planned.

Build cross-cutting capabilities only as required by the first domain. Avoid speculative frameworks and
other future domains.

- [x] Configure EF Core/Npgsql, shared context, domain entity configurations and centralized migration history.
- [x] Implement Household & Identity from the existing domain specification, including Identity-backed users,
  Owner and Member roles, membership administration and aggregate concurrency protection.
- [x] Establish human authentication with Identity and OpenIddict, Authorization Code with PKCE, refresh tokens,
  administrative user and OAuth client provisioning and API authorization policies. No public registration
  endpoint is exposed.
- [ ] System roles, Viewer and invitation/registration workflows remain unimplemented or deferred.
- [x] Establish explicit actor and household authorization: authenticated principal identity, membership-scoped
  household lists, service membership checks for reads and Owner checks for household management mutations.
  Domain and persistence constraints protect membership integrity.
- [ ] Generalized request-scoped household context, EF tenant query filters and centralized tenant write
  enforcement remain unimplemented (accepted design in ADR 0003).
- [x] Implement creation timestamps for Household & Identity, standardized Problem Details,
  Development OpenAPI/Scalar, native logging and health endpoints.
- [ ] Generalized audit field population and durable security audit records remain unimplemented
  (accepted design in ADR 0006).
- [x] Add OAuth lifecycle, protected HTTP operation, cross-household isolation, persistence and concurrency tests
  with disposable synthetic test data. Integration fixtures recreate the database from actual migrations.

Exit: the reference domain implements authenticated operations and rejects unauthorized cross-household
access; migrations and tests support database recreation. Generalized mechanisms and additional account
lifecycle features are not part of the implemented foundation. Do not implement the full MCP server yet.

## 2. Financial Accounts

- [ ] Implement only the agreed Financial Accounts scope from the domain spec, including system-scoped institution data where applicable.
- [ ] Introduce domain-specific repositories, service contracts, request/response DTOs and endpoints using the established patterns.
- [ ] Configure ownership, constraints and relationships; verify institution administration cannot be performed solely by virtue of household ownership.
- [ ] Cover lifecycle rules with unit tests and persistence/tenancy with targeted integration tests.

Exit: the agreed financial account operations work through the API, without leaking entities or violating household ownership.

## 3. Accounting

- [ ] Implement the Accounting specification, including ledger accounts, journal entries, postings and agreed lifecycle rules.
- [ ] Decide exact monetary precision, date semantics, rounding and concurrency behavior from the specification before persisting financial amounts.
- [ ] Introduce cross-domain workflows only where the approved model requires them; verify atomic rollback and no direct cross-domain repository access.
- [ ] Test balanced postings, invalid operations, reversals, tenant boundaries and ledger queries as applicable to the domain spec.
- [ ] Preserve the previously identified future ledger-account hierarchy work as a follow-up rather than silently expanding the first release scope.

Exit: the agreed accounting operations preserve financial invariants and can be exercised reliably through the API. The first three domains are integrated and tested.

## 4. Production foundation

Status: Initial production deployment foundation implemented. Recovery verification and other deferred
operational requirements remain open.

This phase can overlap earlier work once there is a deployable API, but do not expose real financial
operations before security and backup checks pass.

- [x] Establish the Railway Pro production API and PostgreSQL environment, as recorded in
  `docs/operations/deployment.md`; persistent infrastructure is defined in native Railway IaC.
- [x] Configure private networking, production OpenIddict signing/encryption credentials, HTTPS issuer and
  reverse proxy support, and persistent encrypted ASP.NET Core Data Protection keys. The production database
  is Railway-managed; its live version and permissions are not established by repository configuration alone.
- [ ] Separate migration and application runtime database credentials remain outstanding.
- [x] Configure GitHub Actions for PR checks, image builds/publishing and automated Railway deployment.
  GitHub Actions owns image updates by immutable digest; Railway IaC owns persistent infrastructure.
  The publish workflow serializes deployments, checks the current revision, verifies deployment and HTTPS
  readiness, then publishes and verifies a semantic release tag for the deployed revision if not already tagged.
- [x] Package the EF migration bundle in the API image and configure Railway pre-deployment execution.
  Application startup does not run migrations.
- [ ] Verify failure prevents activation and that existing deployments tolerate compatible migrations as
  applicable; configuration alone is not proof of these acceptance exercises.
- [x] Configure readiness health checks and backup schedules in Railway IaC, and document logging and recovery
  procedures.
- [ ] Confirm live cost notifications and backup availability as needed; verify recovery by restoring a backup
  to an isolated target. A configured backup schedule is not a verified recovery procedure.
- [x] Production authentication smoke/acceptance testing is recorded in the operations documentation and
  technical-debt register.

Exit: the committed pipeline builds and deploys verified main revisions, runs pre-deployment migrations
and verifies readiness. Backup restoration remains unverified, so the original full production exit
criteria are not yet all satisfied. No permanent staging environment is provisioned. See
`docs/operations/deployment.md`, `docs/operations/recovery.md` and `docs/technical-debt.md`.

## 5. MCP, ingestion and web (subsequent planning)

After the initial three domains are stable, use the existing domain roadmap to choose the next implementation sequence. The API is sufficient for the first domain implementation pass.

- MCP: expose approved API operations through FastMCP; implement scoped API keys and explicit agent permissions before remote use. Test Grokbot and Cloudflare Access compatibility and origin protection, including denied access and audit attribution. Keep the MCP layer thin.
- Ingestion: plan ingestion and reconciliation boundaries against the existing domain specifications. Do not bypass accounting services or implement duplicate financial logic.
- Web: introduce React/Vite when interaction with the API becomes a bottleneck (likely around ingestion). Choose component libraries and frontend conventions at that time. Avoid prematurely building a complete UI.

## Implementation decisions and validation status

Resolve remaining decisions at the point of implementation, using existing business specifications and an
ADR only for significant changes. The following reconciles the original decision checklist with the
implemented foundations without introducing new design decisions.

| Topic | Current status / when to resolve |
| --- | --- |
| Exact EF commit/transaction coordination and concurrency strategy | Established for Household & Identity through an application-owned unit of work and aggregate optimistic concurrency; cross-domain transactions remain to be addressed when needed |
| Monetary precision, currency handling and rounding | Accounting/financial amount implementation |
| JSON representation of large integer IDs | Before stable client contracts |
| API route details, validation/error conventions and DTO contracts | Reference established; extend as each new domain requires |
| Test fixture isolation and worktree port allocation | Disposable PostgreSQL fixtures and isolated Compose initialization implemented |
| First admin bootstrap and durable security audit storage | Administrative provisioning implemented; durable security audit storage remains planned |
| Railway migration runner, release tag/IaC coordination and approval mechanics | Bundle, pipeline, immutable image ownership and semantic release tagging configured; live approval settings require separate verification |
| Persistent Data Protection key storage | Implemented for production using PostgreSQL and certificate protection |
| Grokbot service-token compatibility and origin protection | Before remote MCP access |
| Frontend library and ingestion technology decisions | Later domain work |

The definition of done for each change is the relevant tests, verified build/checks, reviewed migrations
where applicable, and meaningful commit messages when authorized. Update documentation when architectural
decisions, business definitions or operating procedures materially change.
