# Database Development

Steward uses PostgreSQL 18, EF Core 10, and the Npgsql provider. Persistence belongs to
`Steward.Infrastructure`; the API is the startup project and composition root.

## Local database

From the repository root, start PostgreSQL:

```bash
docker compose up -d --wait postgres
docker compose ps postgres
```

If using Colima, start it first with `colima start`. Docker Desktop is also supported.
The Compose configuration uses a named volume and binds PostgreSQL to localhost.

For native API startup (not EF design-time commands), configure local user secrets from `api/` if needed:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
    "Host=localhost;Port=5433;Database=steward;Username=steward;Password=steward_local" \
    --project src/Steward.Api
```

These credentials are for local development only. Never commit production credentials.

Port 5433 is the default host port to avoid conflicts with other PostgreSQL instances.
For isolated worktrees, verify the intended Compose project and its actual published port before selecting
a connection string. See [Local Development](local-development.md#worktree-isolation).

## Migration conventions

| Setting | Convention |
| --- | --- |
| Migration framework | Native EF Core |
| Database context | `StewardDbContext` |
| Migration project | `Steward.Infrastructure` |
| Startup project | `Steward.Api` |
| Migration directory | `Persistence/Migrations/` within Infrastructure |
| Database schema | PostgreSQL `public` |
| Migration history | Default EF Core history table |
| Local execution | Explicit EF CLI commands or containerized migration bundle |
| Production execution | Railway pre-deployment migration bundle |
| Automatic migration on API startup | Disabled; do not introduce |
| Generated migrations and model snapshot | Tracked in Git |

Domain entities own business invariants. Infrastructure owns persistence mappings through
`IEntityTypeConfiguration<T>` and the Fluent API. Use the existing single `StewardDbContext`.

## Migration commands

Run EF CLI commands from `api/`. Restore the repository's pinned local tool first:

```bash
dotnet tool restore
dotnet ef --version
```

The API's `StewardDbContextFactory` implements `IDesignTimeDbContextFactory<StewardDbContext>`
and builds its configuration exclusively from environment variables.
It does not load user secrets, appsettings files or command-line environment arguments.
Setting `--environment Development` is therefore not sufficient to configure EF tooling.

Set `ConnectionStrings__DefaultConnection` explicitly in the shell used for EF CLI operations.
The following is an example for the default local Compose database only:

```bash
export ConnectionStrings__DefaultConnection="Host=localhost;Port=5433;Database=steward;Username=steward;Password=steward_local"
```

Before running migration commands, confirm the Compose project, published port (for example, with
`docker compose port postgres 5432` from the repository root) and database identity match the intended
isolated local environment. Use the actual worktree port when it differs from the default.
Never use production settings for local EF commands.
Unset the environment variable after finishing if it is no longer needed; it also affects native API
runtime configuration when inherited by the API process.

### Create a migration

Replace `MigrationName` with a descriptive name for the schema change.

```bash
dotnet ef migrations add MigrationName \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api \
    --output-dir Persistence/Migrations
```

### Apply pending migrations

```bash
dotnet ef database update \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api
```

### List migrations

```bash
dotnet ef migrations list \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api
```

### Remove the last unapplied migration

```bash
dotnet ef migrations remove \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api
```

Only use this workflow for an unapplied migration. Do not force removal or rewrite a migration deployed to production.

### Check for pending model changes

```bash
dotnet ef migrations has-pending-model-changes \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api
```

### Containerized migration execution

From the repository root, after confirming the local Compose project and its database:

```bash
./scripts/dev-migrate.sh
```

The script builds the API image and runs its migration bundle against the Compose PostgreSQL service.
`./scripts/dev-up.sh` also runs the bundle before starting the API.
Both use the Compose service's own connection configuration rather than native user secrets.

## Migration lifecycle

1. Implement or update domain entities and their unit tests.
2. Configure persistence mappings in Infrastructure.
3. Generate a migration with a descriptive name.
4. Review the generated `Up()`, `Down()`, and model snapshot changes. Pay particular attention to
destructive operations, data conversions, constraints, indexes, and unintended schema changes.
5. Apply the migration to the verified isolated local PostgreSQL database, inspect migration history,
   check for pending model changes, and verify relevant persistence behavior with disposable integration tests.
6. Run `./scripts/verify.sh` from the repository root (format verification, build and tests).
7. When authorized to commit, keep entity changes, persistence configurations, migration files and the
   updated model snapshot together where practical.

## Guardrails

- Always review generated migrations before applying them.
- Never modify a migration that has already been deployed to production. Create a corrective migration instead.
- Never use `EnsureCreated()` alongside migrations.
- Do not automatically apply migrations during ordinary API startup.
- Coding agents must not apply production migrations directly.
- Do not generate an empty initial migration; the first migration should accompany the first actual domain entities.

## Production deployment

The API Dockerfile builds a migration bundle from the same source revision as the application and
packages it at `/app/steward-migrate`. The committed Railway IaC configures that path as the API
service's pre-deployment command.

After successful CI on main, the publish workflow builds the image, deploys it by immutable digest
and verifies the Railway deployment and public readiness. Railway executes the bundle with the
service's `ConnectionStrings__DefaultConnection` environment configuration before activating the new
deployment. A failed migration must prevent activation; ordinary API startup never applies migrations.

Do not run EF CLI commands or the bundle directly against production. Prefer backward-compatible
migrations, review destructive operations separately, and remember that rolling back an application
image does not reverse migrations. Separate migration and runtime database credentials remain an
outstanding operational requirement.

See [Production Deployment](../operations/deployment.md) and
[Production Recovery](../operations/recovery.md) for the authoritative operating procedures.
