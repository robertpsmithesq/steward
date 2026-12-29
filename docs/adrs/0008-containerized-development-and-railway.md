# ADR 0008: Containerized development and Railway deployment

- Status: Accepted (integration validation pending)
- Date: 2026-12-17

## Context

A fully containerized development environment is easier to reproduce across worktrees. Railway is familiar and offers a simpler operational path than AWS; a permanent staging environment is unnecessary at current scale.

## Decision

Use Docker Compose locally, isolated per worktree, and Railway for production only. Use Railway native IaC, GitHub Actions, private GHCR images and commit-tagged releases; upgrade to Railway Pro before private pulls. Run EF migrations as a Railway pre-deploy operation. Use private database networking, environment-based configuration, native logging/metrics and scheduled backups. Prefer Cloudflare DNS and MCP protection.

## Consequences

Provider-specific infrastructure remains small and the app is portable to AWS later. Local worktrees do not fully reproduce production behavior. Review migration compatibility and infrastructure changes; verify backups. Railway deployment health checks are not continuous uptime monitoring. Exact release automation, migration executable packaging and credential storage must be validated during setup.
