# Database Development

Steward uses PostgreSQL 18, EF Core 10, and the Npgsql provider. Persistence belongs to
`Steward.Infrastructure`; the API is the startup project and composition root.

## Local database

From the repository root, start PostgreSQL:

```bash
docker compose up -d
docker compose ps
```

If using Colima, start it first with `colima start`. Docker Desktop is also supported.
The Compose configuration uses a named volume and binds PostgreSQL to localhost.

From `api/`, configure the local connection string if it has not already been set:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
    "Host=localhost;Port=5433;Database=steward;Username=steward;Password=steward_local" \
    --project src/Steward.Api
```

These credentials are for local development only. Never commit production credentials.

Port 5433 is used to avoid interfering with other postgres instances running on the machine.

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
| Local execution | Manual CLI commands |
| Production execution | Railway pre-deployment step (planned) |
| Automatic migration on API startup | Disabled; do not introduce |
| Generated migrations and model snapshot | Tracked in Git |

Domain entities own business invariants. Infrastructure owns persistence mappings through
`IEntityTypeConfiguration<T>` and the Fluent API. Use the existing single `StewardDbContext`.

## Migration commands

Run all commands in this section from `api/`. Restore the repository's pinned local tool first:

```bash
dotnet tool restore
dotnet ef --version
```

The `Development` environment is specified explicitly so that the startup project loads local user secrets.
Confirm that the effective connection string points to the intended local database before applying changes.
Environment variables can override user secrets.

### Create a migration

Replace `MigrationName` with a descriptive name for the schema change.

```bash
dotnet ef migrations add MigrationName \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api \
    --output-dir Persistence/Migrations \
    -- --environment Development
```

### Apply pending migrations

```bash
dotnet ef database update \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api \
    -- --environment Development
```

### List migrations

```bash
dotnet ef migrations list \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api \
    -- --environment Development
```

### Remove the last unapplied migration

```bash
dotnet ef migrations remove \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api \
    -- --environment Development
```

Only use this workflow for an unapplied migration. Do not force removal or rewrite a migration deployed to production.

## Migration lifecycle

1. Implement or update domain entities and their unit tests.
2. Configure persistence mappings in Infrastructure.
3. Generate a migration with a descriptive name.
4. Review the generated `Up()`, `Down()`, and model snapshot changes. Pay particular attention to
destructive operations, data conversions, constraints, indexes, and unintended schema changes.
5. Apply the migration to the local PostgreSQL database and verify the resulting behavior.
6. Run the standard repository verification commands:
   ```bash
   dotnet format --verify-no-changes
   dotnet build
   dotnet test
   ```
7. Commit the entity changes, persistence configurations, migration files, and updated model snapshot
together where practical.

## Guardrails

- Always review generated migrations before applying them.
- Never modify a migration that has already been deployed to production. Create a corrective migration instead.
- Never use `EnsureCreated()` alongside migrations.
- Do not automatically apply migrations during ordinary API startup.
- Coding agents must not apply production migrations directly.
- Do not generate an empty initial migration; the first migration should accompany the first actual domain entities.

## Production deployment (planned)

Production migrations will run through a Railway pre-deployment step, independently of ordinary API startup.
Production connection settings will be supplied through environment variables or Railway-managed secrets,
not development user secrets. The deployment mechanism and production database permissions have not yet
been implemented and will be finalized during the deployment foundation milestone.
