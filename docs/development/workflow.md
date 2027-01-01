# Development Workflow

## Branching

Steward uses trunk-based development.

All changes target main through short-lived feature branches
and pull requests.

Use isolated Git worktrees when developing concurrent features
or testing independent database changes.

Preserve individual commits. Never squash commits, use rebase
merging or rewrite published branch history.

## Task Delegation

A development assignment should establish:

- Objective and expected behavior.
- Relevant domain specification.
- Scope and exclusions.
- Acceptance criteria.
- Authorization to commit, push or open a pull request.

Agents independently determine ordinary implementation details
within established architectural and business boundaries.

The maintainer retains authority over business definitions,
significant architectural decisions and production operations.

## Implementation

Agents follow AGENTS.md and invoke relevant repository skills.

Implement small, coherent changes rather than unnecessarily
large domain-wide pull requests.

Prefer vertical implementation slices that establish complete,
testable behavior.

Use existing architectural patterns and reference implementations.

## Verification

Run focused tests during development.

Before submitting a change, run:

    ./scripts/verify.sh

Database changes require migration inspection and isolated
local verification.

Report failed or unexecuted checks explicitly.

## Pull Requests

Pull requests must:

- Target main.
- Remain within the assigned scope.
- Contain meaningful Conventional Commits.
- Explain significant implementation decisions.
- Report verification results and limitations.
- Include appropriate release labels.

Use the repository pull request template.

Agents may submit pull requests when authorized, but must
not merge them autonomously.

## Maintainer Review

Review changes for:

- Business correctness.
- Architectural consistency.
- Financial integrity.
- Authorization and tenant isolation.
- Migration compatibility.
- Test quality.
- Scope discipline.

Required GitHub checks must pass before merging.

Merge using:

    gh pr merge --merge --delete-branch

## Deployment and Releases

Successful merges into main initiate automated CI/CD.

GitHub Actions publishes an immutable API container image,
deploys it to Railway and verifies deployment readiness.

A semantic GitHub release is published after successful
deployment verification.

PR labels determine semantic version increments:

- major: breaking change
- minor: backward-compatible functionality
- patch: fixes and maintenance

Category labels determine release note organization.

Never bypass the deployment pipeline during ordinary
development.

## Concurrent Development

Independent work may proceed in separate worktrees.

Coordinate changes involving shared migrations, domain
contracts or cross-domain dependencies.

Do not independently implement overlapping architectural
changes.

Prefer sequential implementation where one task depends
on another task's domain model or persistence contract.
