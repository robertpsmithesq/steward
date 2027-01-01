# Financial Accounts: Must-Address Checklist

Address these in addition to the domain guidance. From the project review on 2027-01-01.

## Before starting

### Decisions

- [x] Accounts can't be deleted for now. Logged as technical debt.
- [x] Opening and closing dates can be edited or cleared like any other field.
- [x] Account type can be edited.
- [x] Household access uses one shared check, and every account lookup is limited to the household. Add database-level
      protection when another household-owned record first links to an account. ADR 0003's automatic query filters wait.
- [x] Institutions stay shared and read-only for household members, as the spec says. They're added with an admin
      command, never hardcoded or seeded through a migration. Real institution names stay out of this public repo.

### Releases

- [ ] Add a `no-release` label that skips both deploy and release.
- [ ] Require exactly one of `major`, `minor`, `patch` or `no-release` before merging.
- [ ] Add `no-release` to the existing label guidance.

### Docs

- [ ] Change household-owned IDs to `bigint` in the Financial Accounts and Accounting specs. Households and financial
      institutions keep GUIDs.
- [ ] Add the decisions above to the Financial Accounts spec.
- [ ] Add three test rules to the testing guide:
  - Every test names a realistic bug it would catch.
  - Each rule is tested once, at the cheapest layer that proves it.
  - For money and access rules, break the code and show the test fails.
- [ ] Fix the `STEWARd_HTTPS_CERTIFICATE_PASSWORD` typo in `.env.example`.
- [ ] Allow rebase merging everywhere the guidance forbids it.

### Example code

- [ ] Keep each business rule in the domain only. Today, `HouseholdService` repeats rules that `Household` already
      enforces: valid names, valid roles, no duplicate members and at least one owner.
  - The domain checks the rule and throws one shared domain exception type with a stable code, such as
    `household.last_owner`.
  - Services keep returning `Result`. Application code translates domain exceptions into the matching
    `ApplicationError` in one shared place, and services don't check the rule first.
  - Translate only known business rules. Anything unexpected stays a real error, so bugs aren't reported as user
    mistakes.
  - Domain methods check every rule before changing anything, so a failed operation never leaves an object half-updated.
  - The service still handles what the domain can't know: who is asking, whether they have access and whether a
    record exists.
  - API request models may still check basic input, such as required fields and length, using the domain's limits.
  - Existing status codes and error codes stay the same.
  - Document the pattern in `docs/development/reference-domain.md` so new domains copy it: the domain throws, and
    services return `Result`. Returning results from the domain isn't banned, but needs a specific reason, such as
    reporting several problems at once.
- [ ] Build responses after saving, so database-generated IDs aren't returned as `0`.
- [ ] Add two lockout tests: repeated failed logins lock the account, and a locked user can't refresh tokens.
- [ ] Delete six low-value tests: `Test1` (in both `UnitTest1.cs` files), `Database_CanConnect`,
      `Database_AllMigrationsApplied`, `DbContext_SeparateScopes_UseSeparateInstances` and
      `Repositories_CanBeResolved`.

## While building

- [ ] Build the shared household access check with the first slice.
  - **Why:** the current check is private to `HouseholdService` and loads the whole household. Without a shared one,
    each new feature would write its own. Account IDs are also sequential, so they're easy to guess.
  - **Expect:** one check in the application layer that looks up only the caller's membership. Owners and members can
    both manage accounts. Outsiders get a 404, as they do today.
  - **Expect:** every account lookup uses the household ID and the account ID together, never the account ID alone.
  - **Expect:** tests cover an owner, a member and an outsider, for both reading and changing accounts.
- [ ] Record which user and client app created or last changed each financial account.
  - **Why:** AI agents will act on a user's behalf. The user alone won't show whether a person or an agent made a
    change, and that can't be reliably worked out later.
  - **Expect:** values come from the access token, never from the request, and are filled in automatically on save, as
    ADR 0006 describes.
  - **Expect:** this applies to financial accounts and later financial records. Leave existing household records alone.
- [ ] Add an admin command that creates an institution from a name supplied when it runs, like `create-user`.
  - **Why:** institutions are shared, so household members can't add them. Seeding them in code would reveal where the
    maintainer banks, because this repo is public.
  - **Expect:** it rejects a name that already exists, ignoring capitalization and extra spaces.
  - **Expect:** tests, examples and docs use fictional names. Add the command to the deployment guide.
- [ ] Add a development-only demo household with sample accounts and fictional institutions.
  - **Why:** development seeding only creates a login client and an optional user, so every new environment starts
    empty.
  - **Expect:** it's created through the application services, so it follows the real rules. It can run repeatedly
    without creating duplicates, and can't run in production.
  - **Expect:** it covers varied cases, such as several account types, a closed account and one with no institution.
  - **Expect:** automated tests still create their own data and never depend on it. Later domains extend it.
- [ ] Work in thin slices.
  - **Why:** large changes are hard to review, and agents tend to add things nobody asked for.
  - **Expect:** each slice delivers one thing a user can do, from database to API, with tests. For example, "register
    an account and list the household's accounts" is a slice. "Add all the entities" isn't.
  - **Expect:** nothing the spec excludes, such as balances, transactions, account numbers or bank connections.

## When it's done

- [ ] Break the code on purpose and check that the tests catch it.
  - **Why:** passing tests don't prove much on their own. In the last review, tests caught all 5 breaks to core
    household rules, but none of the 7 breaks to sign-in and smaller details.
  - **Expect:** work in a throwaway copy, make one break at a time and run the full test suite for each.
  - **Expect:** at minimum, remove the access check, look up an account without its household, allow a closing date
    before the opening date, and stop recording who made a change.
  - **Expect:** report what was caught and missed. For each miss, add a test or explain why it doesn't matter.
- [ ] Prune weak tests.
  - **Why:** agents tend to inflate the test count, which adds upkeep and false confidence.
  - **Expect:** delete tests that can't name a realistic bug, only test the framework, or repeat a rule already proven
    at a cheaper layer.
  - **Expect:** repeat the break check afterward to confirm nothing important was lost. Don't aim for a test count or
    coverage percentage.
- [ ] Review technical debt with the maintainer.
  - **Why:** debt needs a regular time to be considered, so it doesn't interrupt features or get forgotten.
  - **Expect:** add anything deferred during this domain to `docs/technical-debt.md`. The maintainer picks what to fix
    next, if anything.
  - **Expect:** the open Accounting questions listed there are answered before that domain starts.
