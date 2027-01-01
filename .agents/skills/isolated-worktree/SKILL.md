---
name: isolated-worktree
description: Create and manage an isolated Steward development worktree. Use when implementing concurrent features, testing independent database migrations or establishing a separate local development environment.
---

# Isolated Worktree

## Required Context

Read `docs/development/local-development.md`.

Inspect:

    git worktree list
    git status --short
    docker compose ls -a

## Create Worktree

Choose:

- A descriptive task-specific branch.
- A unique worktree path.
- A unique Compose project name.
- Three distinct available host ports.

Do not reuse ports or project names belonging to existing
development environments.

Fetch the current main revision when network access permits.

Create the worktree from the intended main revision.

For example:

    git fetch origin main

    git worktree add \
        -b feat/example \
        ../steward-example \
        origin/main

Do not switch or modify another agent's active worktree.

## Initialize Local Configuration

When a containerized environment is required, initialize
the new worktree from an already configured local worktree:

    ./scripts/worktree-init.sh \
        ../steward-example \
        steward-example \
        5434 5137 7043

The ports above are examples. Verify availability first.

The source environment must contain a local .env file and
trusted development certificate.

Never copy production credentials.

## Start Environment

From the new worktree:

    ./scripts/dev-up.sh
    docker compose ps

Verify that the environment uses its intended project name,
ports, volumes and database.

Native .NET user secrets are shared between worktrees.
Prefer containerized development for concurrent database work.

Browser cookies are hostname-scoped rather than port-scoped.
Use separate browser profiles when testing independent
authentication sessions.

## Development

Perform all implementation and verification within the
assigned worktree.

Use its own database configuration when generating and
applying migrations.

Do not modify another worktree's files, resources or
environment configuration.

## Cleanup

Ordinary shutdown:

    ./scripts/dev-down.sh

This preserves persistent volumes.

Deleting volumes requires explicit authorization and
verification of the intended Compose project.

Inspect uncommitted changes before removing a worktree.

Do not remove another agent's worktree or discard its changes.

## Completion

Report the branch, worktree path, Compose project name
and assigned ports when applicable.

If local configuration or container access is unavailable,
report the limitation rather than improvising an unsafe
environment.
