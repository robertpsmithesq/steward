---
name: verify-changes
description: Verify Steward changes using appropriate unit tests, integration tests, formatting and build checks. Use during implementation and before declaring a task ready for review.
---

# Verify Changes

## Required Context

Read `docs/development/testing.md`.

Inspect existing tests for the affected functionality.

## Select Appropriate Verification

| Changed behavior | Required test coverage |
| --- | --- |
| Domain invariants | Domain unit tests |
| Application use cases | Application unit tests |
| Persistence and constraints | Infrastructure integration tests |
| HTTP contracts | API integration tests |
| Authentication and authorization | Appropriate API and security tests |
| Household isolation | Authorized and unauthorized access tests |
| Concurrency | Independent persistence contexts |
| Schema changes | Migration and persistence verification |

Use existing test projects, frameworks and fixtures.

## Focused Verification

Run affected test projects from `api/` during development.

For example:

    dotnet test --project tests/Steward.Domain.Tests

Use Microsoft.Testing.Platform filtering conventions when
running individual test classes or methods.

Infrastructure and API integration tests require a running
Docker-compatible container runtime.

## Test Quality

Verify both successful and rejected operations.

Where relevant, assert:

- Financial and lifecycle invariants.
- Exact monetary values.
- Authorization boundaries.
- Absence of unauthorized writes.
- Transaction atomicity.
- Final persisted state.
- Structured API errors.

Do not use shared development databases for integration tests.

Use synthetic, independent test data.

Do not weaken assertions or bypass real application behavior
to make tests pass.

## Final Verification

Restore dependencies and tools as needed.

From the repository root, run:

    ./scripts/verify.sh

This verifies formatting, compilation and the complete
automated test suite.

If formatting changes are required, keep them within scope
and inspect the resulting diff.

Review:

    git diff --check
    git status --short
    git diff

## Report Results

Report:

- Checks executed.
- Test projects or test cases exercised.
- Failures and their causes.
- Checks that could not be performed.
- Remaining verification limitations.

Never report an unexecuted check as passing.

Do not declare the task complete while relevant verification
failures remain unexplained.

## Sandboxed Execution

On sandboxed macOS agent environments, MSBuild IPC and
Docker socket access may be restricted.

When these restrictions are known to apply, request approved
outside-sandbox execution for the repository verification
script rather than repeatedly attempting sandboxed execution.

Do not change host permissions, Docker configuration or
repository tooling to circumvent sandbox restrictions.

Report verification limitations when approval is unavailable.
