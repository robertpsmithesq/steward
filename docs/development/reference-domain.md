# Reference Domain Implementation

## Purpose

Household & Identity is Steward's first fully implemented reference domain. Subsequent domains should follow its architectural conventions unless their requirements justify a documented deviation.

The implementation is the authoritative example of how these conventions are applied.

## Architectural boundaries

| Layer | Responsibilities |
|---|---|
| Domain | Entities, aggregate roots, value objects and business invariants |
| Application | Use cases, authorization, orchestration, DTOs, repository interfaces and structured results |
| Infrastructure | Persistence, repository implementations, EF Core mappings and external framework integration |
| API | HTTP contracts, authentication, request validation and response mapping |

Dependencies point inward. Domain and Application must not depend on Infrastructure or API.

The Identity-backed User entity is a deliberate, narrow exception to framework independence in Domain.

## Domain conventions

- Aggregate roots control mutations of their child entities.
- Entity properties use private setters where appropriate.
- Constructors establish valid initial state.
- Business invariants remain enforced by Domain regardless of Application validation.
- Collections are exposed as read-only collections.
- Persistence constructors do not execute normal creation behavior.
- Application services must not bypass aggregate methods to mutate child entities.

Reference: `Steward.Domain/Households/`

## Application conventions

Application services orchestrate use cases and establish authorization before performing mutations or retrieving protected information.

Expected failures are represented using `Result<T>` and `ApplicationError`. Unexpected failures remain exceptions.

Application services determine when changes are committed through `IUnitOfWork`.

Repository interfaces should express actual use-case requirements. Do not introduce generic repositories, expose IQueryable or add unnecessary CRUD operations.

Reference: `Steward.Application/Households/`

## Persistence conventions

- PostgreSQL is the relational database.
- EF Core is the persistence mechanism.
- A single StewardDbContext represents the application database.
- Entity configurations use the Fluent API.
- Aggregate repositories load the state necessary to enforce business invariants.
- Database constraints reinforce domain invariants wherever practical.
- Changes are committed atomically through the unit of work.
- Migrations are explicit and version-controlled.
- Application startup does not automatically apply migrations.

Reference: `Steward.Infrastructure/Persistence/`

## Concurrency

Aggregates with concurrent mutation risks should use optimistic concurrency protection.

The Household aggregate maintains an application-managed version that increments after every successful mutation, including child-entity changes.

EF Core treats this version as a concurrency token.

Infrastructure translates recognized persistence conflicts into Application's ConcurrencyException. Application translates expected conflicts into structured conflict results.

Do not automatically retry failed operations against stale tracked entities. Any retry must reload relevant state and reevaluate authorization and invariants.

## Authentication and authorization

ASP.NET Core Identity manages user credentials. OpenIddict implements OAuth 2.0 and OpenID Connect.

The API uses bearer-token authentication. Interactive authorization uses an Identity cookie.

Household membership and roles are evaluated against current persisted state rather than embedded in access tokens.

Authorization behavior:

- Unauthenticated requests return 401.
- Authenticated outsiders receive 404 for inaccessible household resources.
- Household members without sufficient permissions receive 403.
- Expected state conflicts return 409.

Every household-scoped use case must enforce its own authorization requirements.

## API conventions

Controllers remain thin and delegate business operations to Application services.

Request models represent HTTP input contracts. Application DTOs represent returned application data.

The authenticated caller's identity must come from the authenticated principal, never from a request body.

Structured Application errors are mapped to Problem Details responses with stable machine-readable error codes.

## Implementation sequence for new domains

1. Define the domain model and invariants.
2. Implement entities and aggregate behavior.
3. Write domain unit tests.
4. Configure persistence and generate migrations.
5. Implement repository interfaces and implementations.
6. Implement Application services and authorization.
7. Write Application unit tests.
8. Expose API endpoints.
9. Write persistence integration tests.
10. Write HTTP contract and tenant isolation tests.
11. Update relevant documentation.

Do not introduce new architectural abstractions simply because a new domain is being implemented. Extract shared abstractions when concrete requirements justify them.

## Definition of done

A domain is considered implemented when its business invariants, persistence behavior, application use cases, HTTP contracts and authorization boundaries are verified by appropriate automated tests.

Formatting, compilation and the complete test suite must pass before changes are committed.
