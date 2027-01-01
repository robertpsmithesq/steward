---
name: submit-pull-request
description: Prepare, commit and submit verified Steward changes for maintainer review. Use when authorized to create commits, push a feature branch or open a pull request.
---

# Submit Pull Request

## Authorization

Confirm the task authorizes committing and pushing changes.

Never merge a pull request autonomously.

## Review Changes

Inspect:

    git status --short
    git diff --check
    git diff
    git log --oneline origin/main..HEAD

Verify that changes remain within the requested scope.

Ensure no unrelated files, secrets, real financial data,
database exports or production logs are included.

Use the verify-changes skill before declaring readiness.

## Commit

Use meaningful Conventional Commits:

    feat(accounts): implement financial account lifecycle
    fix(accounting): preserve journal posting invariants
    test(identity): verify household authorization
    docs: clarify migration procedures
    ci: improve deployment verification
    chore(deps): update dependencies

Prefer logically scoped commits.

Stage intended files explicitly.

Preserve individual commits and meaningful boundaries.

Never squash commits, force-push or rewrite published history.

## Push

Push the authorized feature branch:

    git push -u origin HEAD

Do not push directly to main.

## Pull Request

Open a pull request targeting main:

    gh pr create --base main

Include:

- Summary of implemented behavior.
- Important technical decisions.
- Relevant business and security considerations.
- Migration or deployment implications.
- Verification results.
- Known limitations or deferred work.

Avoid speculative claims and unnecessary implementation detail.

## Labels

Select an appropriate semantic version increment:

| Label | Meaning |
| --- | --- |
| major | Breaking change |
| minor | Backward-compatible functionality |
| patch | Fix or internal maintenance |

Use relevant release note categories:

- feature
- bug
- security
- dependencies
- infrastructure
- documentation
- maintenance

Use skip-changelog only when release-note exclusion is
deliberate and appropriate.

Feature and enhancement labels also imply a minor version
increment under the current release configuration.

Do not combine contradictory version labels.

Apply labels using:

    gh pr edit --add-label feature,minor

Choose labels appropriate to the actual change.

## CI Verification

Inspect pull request checks:

    gh pr checks --watch

Investigate relevant failures without weakening required
checks or changing unrelated code.

If the branch must be updated with main, merge main into
the feature branch while preserving published history.

Coordinate conflict resolution when shared migrations or
other overlapping changes are involved.

## Handoff

Report:

- Pull request URL.
- Commit summary.
- Semantic version and category labels.
- Local verification results.
- GitHub check status.
- Any outstanding maintainer decisions.

Stop and await maintainer review.

The maintainer merges using:

    gh pr merge --merge --delete-branch

Never use squash or rebase merging.

Merging into main initiates production CI/CD and automatic
semantic release publication following verified deployment.
