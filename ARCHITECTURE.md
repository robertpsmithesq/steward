# Steward — Architecture

## Purpose and status

Steward is a personal financial management system that models household finances using accounting
principles. Its intended outputs include income statements, cash flow statements, balance sheets
and statements of retained earnings (adapted to household equity).

The current implementation is a repository foundation: a .NET solution, production and unit test
projects, shared build configuration and a minimal ASP.NET Core host. Business domains, persistence,
authentication, ingestion, reporting, MCP and the UI are not yet implemented.

## Repository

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
  docs/adrs/
  .agents/skills/
  .editorconfig
  AGENTS.md
  ARCHITECTURE.md
  README.md
```

Future components: `mcp/` (Python/FastMCP) and `ui/` (React/Vite).

## Implemented application boundaries

| Project | Responsibility | Direct project references |
| --- | --- | --- |
| Steward.Domain | Entities, value objects, invariants and domain logic | None |
| Steward.Application | Use cases and orchestration | Domain |
| Steward.Infrastructure | Persistence and external integrations | Application, Domain |
| Steward.Api | HTTP interface and composition root | Application, Infrastructure |

These are boundaries within one deployable API, not separate services. Organize implementation
by business domain within each layer as functionality is introduced. Project references establish
layer direction; they do not by themselves enforce every business-domain boundary.

Domain and Application have corresponding unit test projects. Shared MSBuild configuration
standardizes .NET 10 and compiler settings; NuGet versions are centrally managed.

## Accepted design direction (not yet implemented)

- Initial domains: Household & Identity, Financial Accounts, Accounting. Use approved domain
  design documents for entity definitions, invariants and scope.
- Accounting is authoritative: journal entries have two or more balanced postings; posted
  journal entries are immutable. Parent ledger accounts are deferred but a near-term extension.
- First business milestone: manually establish an opening position, record financial activity
  and produce an accurate trial balance through the API.
- PostgreSQL via EF Core/Npgsql, one DbContext and one schema, with Fluent API configuration.
- ASP.NET Core Identity, household-scoped authorization and owner/member/viewer roles.
- Domain-owned entities; cross-domain workflows orchestrated at a higher level.
- GUID v7 for high-level identifiers and integer identifiers within households where appropriate;
  exact semantics follow approved domain designs.
- Provider-specific ingestion adapters, followed by reporting and budgeting capabilities.
- Python/FastMCP and React/Vite will consume the API rather than bypass its domain rules.

## Deployment direction (not yet implemented)

Local development and production environments; Railway hosting, GitHub Actions, GHCR images,
and EF Core migrations before deployment. Use trunk-based development and conventional commits.
No staging environment or separate domain microservices are planned initially.

## Documentation

This document describes implemented architecture and explicitly labels accepted future direction.
AGENTS.md defines contribution rules. Domain design documents define business semantics. ADRs
record significant architectural decisions and rationale; skills capture proven procedures.
