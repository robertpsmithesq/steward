# Testing

## Test projects

Steward uses xUnit v3 and maintains four test projects corresponding to its architectural layers.

| Project | Purpose |
|---|---|
| Steward.Domain.Tests | Domain behavior and business invariants |
| Steward.Application.Tests | Use cases, authorization, orchestration and structured failures |
| Steward.Infrastructure.Tests | PostgreSQL persistence, Identity, migrations, constraints and concurrency |
| Steward.Api.Tests | HTTP contracts, authentication, authorization and tenant isolation |

## Domain unit tests

Use real domain entities without external dependencies.

Verify successful operations, rejected operations, invariant preservation and aggregate versioning where applicable.

## Application unit tests

Use real domain entities with substituted repository and persistence interfaces.

NSubstitute is the standard mocking framework.

Verify returned results, authorization behavior, domain mutations, persistence calls and absence of persistence calls for rejected operations.

## Infrastructure integration tests

Use Testcontainers to provision disposable PostgreSQL 18 databases.

Apply the actual EF Core migrations rather than using EnsureCreated.

Use separate dependency injection scopes for writes and subsequent reads to avoid accidentally asserting against tracked in-memory entities.

Integration tests must not connect to the ordinary development database.

Raw SQL may be used in tests when the purpose is to verify database constraints independently of Domain and Application validation.

Concurrency tests should use independent DbContext instances and verify the final persisted state after a rejected write.

## API integration tests

Use WebApplicationFactory and a disposable PostgreSQL database.

Exercise real routing, middleware, serialization, Application services and persistence.

Use the test-only authentication handler for ordinary authenticated endpoint tests. The handler supplies identity and scopes, but must not bypass household authorization.

Use the original application factory for real authentication tests.

The test authentication mechanism must never be registered in production application code.

The Testing environment uses ephemeral OpenIddict signing and encryption keys to avoid persistent certificate dependencies.

## Tenant isolation

Household-scoped endpoints must be tested with authorized and unauthorized users.

Include tests verifying that:

- Users can retrieve only accessible household resources.
- Outsiders cannot discover protected resources by guessing identifiers.
- Ordinary members cannot perform owner-only operations.
- Rejected mutations do not change persisted state.
- Membership and role changes take effect on subsequent requests.

## Test data

Create independent test data with unique identifiers.

Tests must not depend on execution order, development seeders or manually provisioned accounts.

Shared integration fixtures may retain data for the duration of a test collection. Introduce a database reset mechanism if isolation requirements become more complex.

## Naming

Use descriptive test names following the convention:

`Operation_Scenario_ExpectedBehavior`

Use Arrange, Act and Assert structure where practical.

## Running tests

Run commands from the api directory.

```bash
dotnet format
dotnet format --verify-no-changes
dotnet build
dotnet test
```

Individual test projects can be executed using:

```bash
dotnet test --project tests/Steward.Domain.Tests
dotnet test --project tests/Steward.Application.Tests
dotnet test --project tests/Steward.Infrastructure.Tests
dotnet test --project tests/Steward.Api.Tests
```

Infrastructure and API integration tests require a running Docker-compatible container runtime.

On macOS, Colima is supported. Docker socket overrides may be necessary depending on local configuration.

Do not commit machine-specific socket paths or disable container cleanup to work around local configuration issues.

## Verification requirements

All relevant automated tests must pass before a change is committed.

A successful unit test suite is not a substitute for persistence or HTTP integration testing when those boundaries are affected.
