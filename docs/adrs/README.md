# Architecture decision records

These records capture significant decisions from initial technical planning. Read individual ADRs as relevant; `ARCHITECTURE.md` describes the current baseline. For routine implementation details, use source code and commit history. When a significant decision changes, add a new ADR and mark the previous one superseded rather than silently rewriting its rationale.

| ADR | Decision |
| --- | --- |
| 0001 | [Modular monolith and monorepo](0001-modular-monolith-and-monorepo.md) |
| 0002 | [Domain boundaries and persistence layers](0002-domain-boundaries-and-persistence.md) |
| 0003 | [Identity and household authorization](0003-identity-and-household-authorization.md) (amended by ADR 0009) |
| 0004 | [Agent and MCP authentication](0004-agent-and-mcp-authentication.md) |
| 0005 | [Hybrid entity identifiers](0005-hybrid-entity-identifiers.md) |
| 0006 | [Lightweight entity auditing](0006-lightweight-auditing.md) |
| 0007 | [Engineering quality and agent context](0007-engineering-and-agent-context.md) |
| 0008 | [Containerized development and Railway deployment](0008-containerized-development-and-railway.md) |
| 0009 | [Identity integration and standards-based authentication](0009-identity-and-openiddict.md) (authentication foundation implemented; amends ADRs 0003 and 0004) |
