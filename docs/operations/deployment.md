
# Production Deployment

## Environment

Steward has two environments:

- Local development: native .NET or Docker Compose.
- Production: Railway Pro.

There is no permanent staging environment. Use isolated local
worktrees and disposable test databases to verify changes.

Production consists of one API service and one PostgreSQL
service communicating over Railway's private network.
PostgreSQL must not be publicly exposed.

## Configuration Ownership

| Resource | Owner |
| --- | --- |
| Application source | Git |
| Database schema | EF Core migrations |
| Container images | GHCR |
| Deployed API image | GitHub Actions |
| Persistent infrastructure | Railway IaC |
| Application configuration | Railway variables |
| Registry credentials | Railway |
| Deployment credentials | GitHub production environment |
| Database contents | PostgreSQL |

Do not introduce an API image source into Railway IaC.
GitHub Actions owns the deployed image reference.

Railway environment variables are intentionally unmanaged by
IaC. Never import production secrets into the repository.

## Deployment Pipeline

Production deployments occur automatically following successful
CI on main.

1. A pull request is reviewed and merged into main.
2. CI verifies formatting, compilation and automated tests.
3. The Publish API workflow builds the verified Git revision.
4. The container image is published to private GHCR.
5. The deployment job verifies that the revision is current.
6. Railway's GraphQL API updates the API image by digest.
7. Railway initiates a deployment and returns its ID.
8. The pre-deployment command executes EF migrations.
9. The new API container starts.
10. Railway verifies application readiness.
11. GitHub Actions polls the specific deployment until success.
12. GitHub Actions verifies public HTTPS readiness.

The workflow is defined in `.github/workflows/publish.yaml`.

The application is not compiled on Railway.

## Container Images

Images are published to:

    ghcr.io/robertpsmithesq/steward

Each image receives a commit-specific tag:

    sha-<full-git-commit-sha>

The latest tag is also published for convenience but must not
be used as the production deployment reference.

Production deployments use immutable image digests.

Semantic releases are automatically published following
successful production deployment and public readiness
verification.

PR labels determine semantic version increments.
Release Drafter generates categorized release notes.

Every published release includes a semantic Git tag pointing
to the deployed revision, the immutable container image digest
and the Railway deployment identifier.

Failed or skipped deployments do not produce releases.

## GitHub Production Environment

The production environment contains the following secret:

| Secret | Purpose |
| --- | --- |
| RAILWAY_API_TOKEN | Railway workspace API access |

Required environment variables:

| Variable | Purpose |
| --- | --- |
| RAILWAY_SERVICE_ID | Production API service ID |
| RAILWAY_ENVIRONMENT_ID | Production environment ID |
| STEWARD_API_URL | Public HTTPS API origin |

Restrict use of the production environment to main.

The Railway workspace token has broader permissions than an
environment-scoped project token. Treat it as a privileged
production credential.

The deployment workflow must not receive database credentials
or production authentication certificates.

## Railway Configuration

The API uses the following production configuration:

| Variable | Purpose |
| --- | --- |
| ASPNETCORE_ENVIRONMENT | Production |
| ASPNETCORE_HTTP_PORTS | Internal HTTP port, 8080 |
| PORT | Railway target port, 8080 |
| AllowedHosts | Permitted production and health-check hosts |
| ReverseProxy__Enabled | Enable forwarded scheme processing |
| Authentication__Issuer | Canonical public HTTPS issuer |
| ConnectionStrings__DefaultConnection | PostgreSQL connection |
| Authentication__Signing__Certificate | Base64 PKCS#12 |
| Authentication__Signing__Password | Signing certificate password |
| Authentication__Encryption__Certificate | Base64 PKCS#12 |
| Authentication__Encryption__Password | Encryption certificate password |
| Authentication__DataProtection__Certificate | Base64 PKCS#12 |
| Authentication__DataProtection__Password | Data Protection certificate password |

Never place actual production values in this document.

The API listens on internal HTTP port 8080. Railway terminates
public HTTPS. OpenIddict's HTTPS requirement remains enabled.

Forwarded scheme processing trusts the immediate reverse proxy.
Private workloads with direct access to the API must therefore
remain trusted.

Production OpenAPI and Scalar endpoints are disabled.

## Infrastructure Changes

Infrastructure is defined in `.railway/railway.ts`.

Before changing infrastructure:

1. Verify the intended Railway project and environment.
2. Make the infrastructure change on a feature branch.
3. Run `railway config plan`.
4. Review all proposed changes.
5. Obtain explicit maintainer approval before applying.
6. Verify production health and configuration afterward.

Never apply a plan that unexpectedly changes image sources,
registry credentials, database volumes, networking, or secrets.

A clean plan does not require an apply.

## Database Migrations

EF migrations are generated and reviewed during development.

Railway executes the following pre-deployment command:

    /app/steward-migrate

A failed migration must prevent the new application deployment
from proceeding.

The application does not automatically migrate the database
during startup.

Prefer backward-compatible schema changes. Review destructive
migrations separately and take a verified backup beforehand.

Rolling back an application image does not roll back the
database schema.

## Health and Verification

- `/health`: application liveness.
- `/health/ready`: database connectivity and readiness.
- `/.well-known/openid-configuration`: OAuth discovery.

Railway readiness timeout: 120 seconds.

A successful readiness check does not establish continuous
availability or complete business functionality.

Production OAuth acceptance testing covers authorization code
flow, PKCE, authenticated API requests, refresh token exchange
and authentication persistence across container replacements.

## Administrative Operations

Administrative provisioning is executed inside the production
API container using Railway SSH.

Supported commands:

    dotnet /app/Steward.Api.dll admin create-user
    dotnet /app/Steward.Api.dll admin create-client

Provide administrative configuration through temporary
environment variables. Never store a user's password in
persistent Railway variables or shell history.

There is no public registration endpoint.

The production smoke-test OAuth client is not the future web
application client.

Administrative operations require explicit maintainer approval.

## Troubleshooting

Inspect GitHub Actions first to identify the failing stage:

- CI failure: resolve application or test issues.
- Publishing failure: inspect GHCR authentication and build logs.
- Railway API failure: inspect token scope and GraphQL errors.
- Migration failure: inspect Railway pre-deployment logs.
- Startup failure: inspect configuration and certificate errors.
- Readiness failure: inspect database connectivity and networking.

Do not rotate unrelated credentials or alter infrastructure
until the failing subsystem has been identified.

See `recovery.md` for recovery and rollback procedures.
