---
name: database-migration
description: Generate, inspect and verify EF Core migrations using Steward's PostgreSQL persistence conventions. Use for entity mapping changes, schema changes, constraints, indexes and migration troubleshooting.
---

# Database Migration

## Required Context

Read:

- `docs/development/database.md`.
- `docs/development/local-development.md`.
- Relevant domain specifications.

Inspect StewardDbContext, existing entity configurations,
the model snapshot and recent migrations.

## Establish a Safe Environment

Confirm the target is an isolated local PostgreSQL database.

Verify the Compose project, host port and database identity.

The design-time DbContext factory uses the
ConnectionStrings__DefaultConnection environment variable.

Do not assume native user secrets select the correct database
in a concurrent worktree.

Never use production connection settings.

## Generate

From `api/`, restore the local EF tool:

    dotnet tool restore

Set the connection string for the verified local database.

Generate a descriptively named migration:

    dotnet ef migrations add MigrationName \
        --project src/Steward.Infrastructure \
        --startup-project src/Steward.Api \
        --output-dir Persistence/Migrations

## Review

Inspect:

- Migration Up and Down operations.
- Updated model snapshot.
- Table and column definitions.
- Monetary precision and scale.
- Foreign keys and deletion behavior.
- Unique constraints and indexes.
- Tenant relationship constraints.
- Data conversion and destructive operations.
- Compatibility with the currently deployed application.

Unexpected destructive operations require maintainer approval.

Do not apply an unexplained generated migration.

## Verify

Apply the migration to the isolated local database.

For native development, use the documented EF CLI commands.

For containerized development, use:

    ./scripts/dev-migrate.sh

Verify migration history and relevant persistence behavior.

Run integration tests using the existing disposable PostgreSQL
fixtures.

Check that no pending model changes remain after migration
generation.

## Completion

Keep entity changes, EF configurations, generated migrations
and the model snapshot consistent.

Report schema changes, compatibility considerations and
migration verification results.

## Guardrails

- Never apply migrations directly to production.
- Never rewrite previously deployed migrations.
- Never manually alter migration history to bypass failures.
- Never use EnsureCreated alongside migrations.
- Never enable automatic production migrations on startup.
- Never reset a shared or unidentified database.
- Do not assume application rollback reverses schema changes.

Production migrations execute through the Railway
pre-deployment migration bundle.
