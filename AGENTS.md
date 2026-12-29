# Steward — Agent Instructions

## Scope

Follow the approved domain designs and ARCHITECTURE.md. Implement only the requested scope.
Distinguish existing functionality from planned functionality. Ask before changing architectural
boundaries, adding external dependencies, or introducing significant new patterns.

## Architecture

- Maintain a modular monolith, organized by business domain within architectural layers.
- Domain owns entities, value objects, business rules and invariants; it depends on no other project.
- Application owns use cases, orchestration and application-level abstractions.
- Infrastructure implements persistence and external integrations.
- API owns HTTP concerns and dependency injection composition, not business rules.
- Keep cross-domain orchestration above individual domains. Do not reach into another domain's
  implementation internals or introduce circular dependencies.
- Keep accounting authoritative for financial activity. Do not bypass journal invariants or create
  competing sources of financial truth.
- Use one EF Core DbContext and one PostgreSQL schema when persistence is introduced.
- Enforce household isolation and authorization at appropriate boundaries when implemented.

## Development

- Prefer straightforward code over speculative abstractions and premature optimization.
- Follow .editorconfig and shared build settings; use a 120-character line-length convention.
- Manage NuGet versions in api/Directory.Packages.props and CLI tools through the local manifest.
- Do not suppress warnings or weaken analyzers merely to make a build pass.
- Keep secrets, credentials and personal financial data out of source control, tests and logs.
- Use focused changes and conventional commit messages; do not commit or push unless requested.
- Write unit tests for new domain behavior and application orchestration where relevant.
- Update ARCHITECTURE.md when implemented architecture changes; record significant decisions
  in docs/adrs/. Keep procedural workflows in .agents/skills/ when established.

## Verification

For API changes, run from api/:

```sh
dotnet tool restore
dotnet restore
dotnet format --verify-no-changes
dotnet build
dotnet test
```

Report failed or skipped checks and any remaining limitations. Do not claim unverified success.
