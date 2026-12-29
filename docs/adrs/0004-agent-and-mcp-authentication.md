# ADR 0004: Agent and MCP authentication

- Status: Accepted (integration validation pending)
- Date: 2026-12-17

## Context

Grokbot is the primary external agent. The existing Cloudflare edge is a possible access-control layer, but the backend must retain authority over household and financial permissions.

## Decision

Use scoped, hashed, revocable backend API keys for programmatic identities. Prefer Cloudflare Access service credentials for remote MCP access, subject to compatibility and origin-bypass testing. Map verified clients to scoped backend identities. A direct MCP bearer-token fallback is acceptable if needed; defer full MCP OAuth and third-party identity federation.

## Consequences

The preferred approach avoids maintaining a full authorization server. Cloudflare is an external gate, not a substitute for API authorization. Verify Grokbot custom-header handling and end-to-end identity attribution before enabling remote financial writes. Do not expose an unprotected origin or reuse unrestricted credentials.
