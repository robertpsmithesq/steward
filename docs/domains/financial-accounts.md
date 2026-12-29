# Financial Accounts

## Purpose

Represent the real-world financial accounts through which a household holds, borrows, and moves money. This domain identifies and organizes accounts; Accounting is responsible for recording financial activity and deriving balances.

## 1. Entities

### FinancialInstitution

Represents a globally registered institution that holds or services financial accounts. Institutions are application-owned reference data shared across households.

| Property | Type | Notes |
|---|---|---|
| Id | Guid | Primary key |
| Name | string | |
| CreatedAt | DateTimeOffset | |

### FinancialAccount

Represents a real-world financial account belonging to a household.

| Property | Type | Notes |
|---|---|---|
| Id | Guid | Primary key |
| HouseholdId | Guid | Foreign key |
| FinancialInstitutionId | Guid? | Nullable foreign key |
| Name | string | |
| Type | FinancialAccountType | Enum |
| OpenedOn | DateOnly? | May be historically unknown |
| ClosedOn | DateOnly? | Null if not closed |
| CreatedAt | DateTimeOffset | |

### FinancialAccountType (enum)

| Value | Description |
|---|---|
| Checking | Standard bank checking account |
| Savings | Savings or high-yield savings account |
| CreditCard | Revolving credit card account |
| Brokerage | General investment account |
| Retirement | Retirement account, such as an IRA or 401(k) |
| Loan | Account associated with a borrowing arrangement |
| Cash | Physical cash held by the household |
| CertificateOfDeposit | Bank certificate of deposit |
| MoneyMarket | Money market deposit account |
| HealthSavings | Health savings account (HSA) |
| DigitalWallet | Digital payment account with stored funds |
| LineOfCredit | Personal line of credit or HELOC |

Account types describe financial arrangements rather than their underlying assets, liabilities, or accounting classifications.

## 2. Entity relationship diagram

```mermaid
erDiagram
    Household ||--o{ FinancialAccount : "owns"
    FinancialInstitution o|--o{ FinancialAccount : "services"

    Household {
        Guid Id PK
    }

    FinancialInstitution {
        Guid Id PK
        string Name
        DateTimeOffset CreatedAt
    }

    FinancialAccount {
        Guid Id PK
        Guid HouseholdId FK
        Guid FinancialInstitutionId FK "Nullable"
        string Name
        FinancialAccountType Type
        DateOnly OpenedOn "Nullable"
        DateOnly ClosedOn "Nullable"
        DateTimeOffset CreatedAt
    }
```

A household owns its financial accounts. Each account may optionally reference a globally registered institution. Household belongs to the Household & Identity domain.

## 3. Domain invariants

- A financial account must belong to exactly one household.
- A financial account may reference a globally registered financial institution.
- A financial account must have a valid account type.
- A closing date cannot precede a known opening date.
- Closing an account must not remove its historical financial records.

## 4. Ubiquitous language

| Term | Meaning |
|---|---|
| Financial Institution | An organization that holds or services financial accounts. |
| Financial Account | A real-world account through which a household holds, borrows, or moves money. |
| Account Type | The functional purpose of a financial account. |
| Open Account | An account not yet closed as of the date being considered. |
| Closed Account | An account closed as of the date being considered, retained for historical purposes. |

## 5. Initial user stories

- As a user, I can select a registered financial institution to organize my financial accounts.
- As a user, I can register a financial account with or without an associated institution.
- As a user, I can view my household's financial accounts grouped by institution or account type.
- As a user, I can update my financial account's identifying information.
- As a user, I can record the opening and closing dates of an account without losing its financial history.

## 6. Scope decisions

Account balances, opening balances, transactions, external account identifiers, account numbers, bank integrations, credentials, interest rates, credit limits, and investment holdings are excluded from this domain's initial implementation.

Financial institutions are globally registered reference data. Household members cannot independently rename or delete shared institutions. Institution registry administration is an application-level responsibility. Accounts do not require an institution, allowing physical cash and manually managed accounts to be represented.

USD is an application-wide assumption; currency properties and multicurrency support are out of scope.

Account lifecycle is represented by nullable opening and closing dates. Active status is derived rather than persisted. A single opening and closing period is supported per account; reopening history and lifecycle log tables are deferred. Unknown opening dates limit historical determination of whether an account existed on a given date.

EducationSavings, CryptoWallet, and Prepaid account types are deferred. Loan subtypes and investment instruments belong to their respective financial domains.

Financial accounts and ledger accounts are distinct concepts. A financial account may correspond to multiple ledger accounts, and ledger accounts need not correspond to a financial account. The Accounting domain defines this relationship.

**Total domain footprint:**

- 2 entities
- 1 enum
- 5 domain invariants
- 5 initial user stories

Additional complexity is deferred until another domain or a concrete user story requires it.
