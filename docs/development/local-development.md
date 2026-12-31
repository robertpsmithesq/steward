# Local Development

## Prerequisites

- Git
- .NET 10 SDK matching global.json
- Docker-compatible container runtime
- Docker Compose

Colima is supported on macOS. Docker Desktop is not required.

## Initial configuration

Copy `.env.example` to `.env` and populate the local development credentials.

Export a trusted ASP.NET Core HTTPS development certificate to `.certs/steward.pfx` using the password configured in `.env`.

Neither `.env` nor `.certs/` may be committed.

## Containerized development

Run the following commands from the repository root:

| Command | Purpose |
|---|---|
| `./scripts/dev-up.sh` | Build, migrate and start the environment |
| `./scripts/dev-down.sh` | Stop containers while preserving data |
| `./scripts/dev-migrate.sh` | Build and execute the migration bundle |
| `./scripts/verify.sh` | Verify formatting, compilation and automated tests |
| `docker compose logs -f api` | View application logs |

The default environment exposes:

- API HTTP: http://localhost:5136
- API HTTPS: https://localhost:7042
- Scalar: https://localhost:7042/scalar/v1
- PostgreSQL: localhost:5433

All published ports bind to localhost.

## Native development

Start PostgreSQL independently:

```bash
docker compose up -d postgres
```

Run the API from the api directory:

```bash
dotnet run --project src/Steward.Api --launch-profile https
```

Native application configuration uses .NET user secrets.

Stop the containerized API before starting the native API when both use the default host ports.

## Database migrations

Database migrations are explicit and are not automatically applied during application startup.

The API container image includes an EF Core migration bundle corresponding to the same source version as the published application.

Generating migrations requires the .NET SDK and EF Core CLI. Executing the migration bundle does not.

The design-time DbContext factory retrieves its connection string from the ConnectionStrings__DefaultConnection environment variable.

## Worktree isolation

Each isolated environment must have a unique Compose project name and unique available host ports.

Create a worktree and initialize its configuration:

```bash
git worktree add -b feature/example ../steward-example

./scripts/worktree-init.sh \
    ../steward-example \
    steward-example \
    5434 5137 7043

cd ../steward-example

./scripts/dev-up.sh
```

Each Compose project has independent containers, networks, PostgreSQL data, OpenIddict certificates and Data Protection keys.

Worktrees may reuse the trusted localhost HTTPS certificate.

Do not change an initialized worktree's HTTPS port without updating its registered development OAuth redirect URI.

Browser cookies are scoped to hostnames rather than ports. Use independent browser profiles when authentication state conflicts across local environments.

Native .NET user secrets are not isolated between worktrees. Containerized development is recommended for concurrent feature development.

## Data preservation

Ordinary environment shutdown preserves persistent volumes.

Never execute `docker compose down --volumes` against an environment unless its database and authentication state are intentionally being deleted.

Verify the Compose project identity before removing isolated worktree volumes.

## Security

Local development credentials are not production credentials.

Private keys and populated environment files must remain outside version control and container build contexts.

The development environment must not be exposed publicly.
