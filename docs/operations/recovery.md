
# Production Recovery

## Recovery Principles

Preserve financial data, authentication state and database
integrity before restoring application availability.

Never delete production resources, reset the database, restore
over the live database, or reverse migrations without explicit
maintainer authorization.

Prefer reversible recovery operations. Preserve logs and
deployment identifiers when investigating failures.

## Application Rollback

Application rollback is appropriate when a newly deployed
application revision introduces a regression.

1. Identify the last known-good deployment and image digest.
2. Inspect migrations applied since that deployment.
3. Verify the previous application remains compatible with
   the current database schema.
4. Obtain maintainer approval.
5. Redeploy the known-good image through Railway.
6. Verify readiness, authentication and affected functionality.
7. Revert or correct the source change through a pull request.

Application rollback does not reverse database migrations.

Do not use the mutable latest image tag for rollback.

A subsequent successful merge into main will resume normal
automatic deployment. Reconcile the source code with the
recovered production revision before deploying again.

## Failed Database Migration

If a pre-deployment migration fails:

1. Inspect migration and PostgreSQL logs.
2. Determine which migrations were successfully applied.
3. Inspect the EF migration history.
4. Determine whether schema changes were partially applied.
5. Identify a safe corrective migration or recovery procedure.

Do not manually modify EF migration history to bypass an error.

Do not assume that a failed deployment implies every database
change was rolled back.

Prefer a reviewed forward migration over destructive reversal.

## Database Backups

Railway-native PostgreSQL volume backups are configured with
daily, weekly and monthly schedules.

Backup availability and retention must be verified in Railway.

A successful backup schedule does not establish that recovery
will succeed.

Restore testing remains an outstanding operational requirement.

### Restore Testing

Perform restore testing in an isolated recovery environment:

1. Select an appropriate backup.
2. Restore to a separate volume or service.
3. Verify database connectivity and migration history.
4. Verify representative records and application invariants.
5. Test authentication with the corresponding credentials.
6. Record the results.
7. Remove temporary resources after explicit approval.

Never test restoration by overwriting the live database.

Formal recovery time and recovery point objectives, off-site
backups and automated restore testing are deferred.

## Authentication Recovery

Production authentication depends on:

- OpenIddict signing certificate and private key.
- OpenIddict encryption certificate and private key.
- ASP.NET Core Data Protection certificate and private key.
- Persisted Data Protection keys in PostgreSQL.
- Persisted Identity and OpenIddict records.
- The canonical HTTPS issuer configuration.

Keep encrypted recovery copies of all three PKCS#12 files and
their passwords in secure external storage.

Railway variables alone must not be the only recoverable copy
of production certificate material.

Replacing authentication certificates without a rotation plan
can invalidate existing tokens and browser sessions.

Losing the Data Protection certificate may make persisted
Data Protection keys unreadable.

Losing persisted Data Protection keys can invalidate existing
browser sessions even when the certificate is available.

## Certificate Rotation

Certificate rotation is not yet automated.

Maintain an inventory of certificate purposes, expiration dates
and recovery locations without recording secret values.

Plan rotation before expiration.

A complete rotation procedure must account for:

- Overlapping old and new signing credentials.
- Continued decryption of previously issued tokens.
- Continued decryption of persisted Data Protection keys.
- Token and session lifetimes.
- Database backups containing older encrypted material.
- Verification before retiring previous credentials.

Do not simply replace all certificate variables and assume
existing authentication state will remain valid.

Emergency replacement may intentionally invalidate sessions
or tokens when compromise is suspected.

## Deployment Credential Rotation

### GHCR Registry Token

Railway uses a GitHub registry credential to pull private
application images.

Before expiration:

1. Generate a replacement credential with the required scope.
2. Update Railway registry credentials.
3. Verify that a new deployment can pull its image.
4. Revoke the previous credential.

### Railway API Token

GitHub Actions uses a workspace-scoped Railway API token.

Before expiration or suspected compromise:

1. Generate an appropriate replacement token.
2. Update the GitHub production environment secret.
3. Verify access and a successful deployment.
4. Revoke the previous credential.

Never commit credentials or include their values in logs,
documentation or issue descriptions.

## Suspected Secret Exposure

1. Revoke or rotate the affected credential immediately.
2. Assess the resources and data accessible to that credential.
3. Inspect relevant repository, deployment and service logs.
4. Remove the exposed value from active configuration.
5. Determine whether repository history remediation is needed.
6. Verify normal operation using replacement credentials.

Deleting a secret from the latest Git commit does not remove
it from repository history or invalidate the credential.

## Current Recovery Limitations

- No verified database restore exercise.
- No automated certificate rotation.
- No automated off-site database backups.
- No formal recovery objectives.
- No automated application rollback.
- No high-availability deployment.
- No dedicated external uptime monitoring.

These limitations are accepted for the initial deployment but
must be reconsidered as Steward holds more important data or
supports additional users.
