# Budget v3 — Initial implementation roadmap

Status: Planned · 2026-12-17

This is an execution sequence, not a replacement for the existing domain design documents. Treat those specifications as authoritative for entities, operations and business invariants. Keep the first release small; implement each phase only when its prerequisites are satisfied. No dates or effort estimates are assumed.

## 0. Repository foundation

Establish the minimum development environment before writing business functionality.

- [ ] Add the initial architecture documents and existing domain specs without rewriting them.
- [ ] Scaffold the .NET 10 solution, one ASP.NET Core API project, unit and integration test projects.
- [ ] Configure `global.json`, `Directory.Packages.props`, `Directory.Build.props`, the local `dotnet-ef` manifest and a lightweight `.editorconfig`.
- [ ] Add API and PostgreSQL development containers, Compose configuration, ignored `.env` and a non-secret example. Enable bind mounts/hot reload and independent worktree project names, volumes and ports.
- [ ] Add minimal setup, development, migration and test scripts as needed. Add a README with actual commands once verified.
- [ ] Establish a disposable integration database and test runner; prove the database is reachable and migrations can be applied independently of the development database.
- [ ] Initialize basic CI when the build/test commands stabilize. Protect `main` and use Conventional Commits.

Exit: a fresh checkout can build, start, format and test the API with Docker; two worktrees can run without colliding.

## 1. Backend foundation and Household & Identity

Build cross-cutting capabilities only as required by the first domain. Avoid speculative frameworks and other future domains.

- [ ] Configure EF Core/Npgsql, shared context, domain entity configurations and centralized migration history.
- [ ] Implement Household & Identity from the existing domain specification, including Identity user keys, system roles and membership roles.
- [ ] Establish human authentication, safe initial administrator bootstrap, invite-only registration and required authorization policies.
- [ ] Establish validated actor/household context, tenant-aware query filters, write checks and relevant security integration tests.
- [ ] Implement audit field population, standardized Problem Details, OpenAPI, structured logs and health endpoints.
- [ ] Prove one authenticated end-to-end operation and isolation across two households. Create only the minimal test/reference data required.

Exit: authentication and authorization work; unauthorized cross-household access fails; the initial database can be recreated from migrations. Do not implement the full MCP server yet.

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

This phase can overlap earlier work once there is a deployable API, but do not expose real financial operations before security and backup checks pass.

- [ ] Upgrade Railway to Pro before private GHCR pulls. Provision one production project/environment with API and PostgreSQL using native Railway IaC; review the initial plan.
- [ ] Configure private networking, production credentials, HTTPS, restricted database roles and persistent ASP.NET Core Data Protection keys. Select the supported PostgreSQL version.
- [ ] Set up GitHub Actions for PR checks, image builds/publishing, and Railway release automation. Coordinate IaC and release image updates so neither overwrites the other's state. Use immutable commit tags or digests and serialize production releases.
- [ ] Package and exercise the pre-deploy EF migration command; verify failure prevents activation and that existing deployments tolerate compatible migrations.
- [ ] Configure readiness health checks, logs, cost notifications and scheduled backups; verify recovery by restoring to an isolated target.
- [ ] Conduct a production smoke test with synthetic data before onboarding real financial data.

Exit: a reviewed commit can be built and deployed reproducibly; the API passes readiness, migrations run safely, and backup restoration is verified. No staging environment is provisioned.

## 5. MCP, ingestion and web (subsequent planning)

After the initial three domains are stable, use the existing domain roadmap to choose the next implementation sequence. The API is sufficient for the first domain implementation pass.

- MCP: expose approved API operations through FastMCP; implement scoped API keys and explicit agent permissions before remote use. Test Grokbot and Cloudflare Access compatibility and origin protection, including denied access and audit attribution. Keep the MCP layer thin.
- Ingestion: plan ingestion and reconciliation boundaries against the existing domain specifications. Do not bypass accounting services or implement duplicate financial logic.
- Web: introduce React/Vite when interaction with the API becomes a bottleneck (likely around ingestion). Choose component libraries and frontend conventions at that time. Avoid prematurely building a complete UI.

## Implementation decisions still to validate

These are intentionally not settled in the initial documentation. Resolve at the point of implementation, using existing business specifications and an ADR only for significant changes.

| Topic | When to resolve |
| --- | --- |
| Exact EF commit/transaction coordination and concurrency strategy | First multi-entity or cross-domain write |
| Monetary precision, currency handling and rounding | Accounting/financial amount implementation |
| JSON representation of large integer IDs | Before stable client contracts |
| API route details, validation/error conventions and DTO contracts | First endpoints |
| Test fixture isolation and worktree port allocation | Repository foundation |
| First admin bootstrap and durable security audit storage | Identity implementation |
| Railway migration runner, release tag/IaC coordination and approval mechanics | Production foundation |
| Persistent Data Protection key storage | Before browser sessions in production |
| Grokbot service-token compatibility and origin protection | Before remote MCP access |
| Frontend library and ingestion technology decisions | Later domain work |

The definition of done for each change is the relevant tests, verified build/checks, reviewed migrations where applicable, and meaningful commit messages. Update documentation only when architectural decisions or business definitions change.
