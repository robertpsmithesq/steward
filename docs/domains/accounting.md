# Accounting

## Purpose

Maintain an authoritative record of a household's financial position and economic activity through double-entry accounting.

Provide the underlying data necessary to produce the income statement, cash flow statement, balance sheet, and statement of retained earnings (or changes in equity) without independently maintained balances or transaction totals.

## 1. Entities

### LedgerAccount

Represents an account within a household's chart of accounts. It is the accounting representation of an asset, liability, equity component, revenue source, or expense.

| Property | Type | Notes |
|---|---|---|
| Id | Guid | Primary key |
| HouseholdId | Guid | Foreign key |
| FinancialAccountId | Guid? | Nullable foreign key |
| Name | string | |
| Type | LedgerAccountType | Enum |
| IsCashOrCashEquivalent | bool | Identifies cash assets for cash flow reporting |
| CreatedAt | DateTimeOffset | |

A financial account may correspond to multiple ledger accounts. A ledger account need not correspond to a financial account. Expense and revenue accounts are household-wide and can receive postings originating from different financial accounts.

### LedgerAccountType (enum)

| Value | Normal balance |
|---|---|
| Asset | Debit |
| Liability | Credit |
| Equity | Credit |
| Revenue | Credit |
| Expense | Debit |

Normal balances are conventions, not restrictions on the direction of individual postings. Contra accounts, such as accumulated depreciation, may have balances opposite to the normal balance of their type.

### JournalEntry

Represents a complete, balanced accounting event. It is the aggregate root responsible for its collection of journal postings.

| Property | Type | Notes |
|---|---|---|
| Id | Guid | Primary key |
| HouseholdId | Guid | Foreign key |
| TransactionDate | DateOnly | Required; default basis for accounting and reporting |
| PostedDate | DateOnly? | Date posted by the financial institution, if known |
| Description | string | |
| CreatedAt | DateTimeOffset | Date recorded in the application |

A journal entry contains two or more postings. It does not independently store an amount, balance, or financial account. The number of debit and credit postings need not be equal; their monetary totals must be equal.

### JournalPosting

Represents an individual debit or credit against a ledger account within a journal entry. It is a child entity of the journal entry aggregate.

| Property | Type | Notes |
|---|---|---|
| Id | Guid | Primary key |
| JournalEntryId | Guid | Foreign key |
| LedgerAccountId | Guid | Foreign key |
| Amount | decimal | Strictly positive monetary amount |
| Direction | PostingDirection | Enum |
| CashFlowCategory | CashFlowCategory? | Required for cash postings; null otherwise |

### PostingDirection (enum)

| Value | Description |
|---|---|
| Debit | Debit to a ledger account |
| Credit | Credit to a ledger account |

### CashFlowCategory (enum)

| Value | Description |
|---|---|
| Operating | Ordinary income and expenses, including interest payments under the initial reporting convention |
| Investing | Acquisition or disposal of investments and long-term assets |
| Financing | Borrowing, principal repayment, and applicable equity financing |
| InternalTransfer | Movement between cash or cash-equivalent accounts |
| OpeningBalance | Establishment of the initial cash position |

InternalTransfer and OpeningBalance are accounting designations, not cash flow statement sections. A journal entry may contain multiple cash postings with different cash flow classifications.

## 2. Entity relationship diagram

```mermaid
erDiagram
    Household ||--o{ LedgerAccount : "owns"
    Household ||--o{ JournalEntry : "owns"
    FinancialAccount o|--o{ LedgerAccount : "represented by"
    JournalEntry ||--|{ JournalPosting : "contains"
    LedgerAccount ||--o{ JournalPosting : "receives"

    Household {
        Guid Id PK
    }

    FinancialAccount {
        Guid Id PK
    }

    LedgerAccount {
        Guid Id PK
        Guid HouseholdId FK
        Guid FinancialAccountId FK "Nullable"
        string Name
        LedgerAccountType Type
        bool IsCashOrCashEquivalent
        DateTimeOffset CreatedAt
    }

    JournalEntry {
        Guid Id PK
        Guid HouseholdId FK
        DateOnly TransactionDate
        DateOnly PostedDate "Nullable"
        string Description
        DateTimeOffset CreatedAt
    }

    JournalPosting {
        Guid Id PK
        Guid JournalEntryId FK
        Guid LedgerAccountId FK
        decimal Amount
        PostingDirection Direction
        CashFlowCategory CashFlowCategory "Nullable"
    }
```

Household and FinancialAccount belong to previously defined domains. A journal entry contains at least two postings (2..*); Mermaid's one-or-more notation does not express the minimum of two, which is enforced by the domain.

## 3. Domain invariants

- Every ledger account and journal entry must belong to exactly one household.
- A ledger account may only reference a financial account within its own household.
- Every journal entry must contain at least two postings, with at least one debit and one credit.
- The total monetary amount of debits must equal the total monetary amount of credits within each journal entry.
- Every posting must have a strictly positive amount and a valid direction.
- Every posting must reference a ledger account belonging to the journal entry's household.
- A journal entry and its postings must be validated and persisted atomically. Postings cannot be created or modified independently of their aggregate root.
- Recorded accounting effects are immutable: transaction date, ledger account, amount, direction, and cash flow classification cannot be edited, and recorded entries and postings cannot be deleted. Corrections require subsequent balanced entries. A previously unknown PostedDate may be populated later without changing the accounting effects.
- Only asset ledger accounts may be designated as cash or cash equivalents.
- Every posting to a cash or cash-equivalent ledger account must have a valid cash flow category; noncash postings must not have one.
- Postings classified as InternalTransfer must net to zero within each journal entry.
- A ledger account's accounting type, cash designation, and financial account association cannot be changed after it has received postings. Ledger accounts referenced by postings cannot be deleted.

**Fundamental invariant:** Sum of debits = sum of credits.

## 4. Ubiquitous language

| Term | Meaning |
|---|---|
| Chart of Accounts | The organized collection of a household's ledger accounts. |
| Ledger Account | An account against which accounting effects are recorded. |
| General Ledger | The household's recorded accounting entries and postings, organized by ledger account. |
| Journal Entry | A complete, balanced record of an accounting event. |
| Posting | An individual debit or credit within a journal entry. |
| Debit | An increase in the debit balance or a decrease in the credit balance of an account. |
| Credit | An increase in the credit balance or a decrease in the debit balance of an account. |
| Account Balance | The cumulative net effect of postings against a ledger account. |
| Opening Balance | The initial recognized financial position of an account. |
| Transaction Date | The date of economic activity, used by default for accounting recognition and reporting. |
| Posted Date | The date a financial institution posts the activity, if applicable and known. |
| Cash or Cash Equivalent | Cash or a qualifying highly liquid, short-term investment included in the cash flow reporting boundary. |
| Trial Balance | A summary of ledger account balances used to verify that total debits and credits remain equal. |

## 5. Initial user stories

- As a user, I can create and view my household's chart of accounts.
- As a user, I can associate ledger accounts with registered financial accounts.
- As a user, I can establish my initial financial position through opening balance entries.
- As a user, I can record a balanced journal entry representing financial activity, including split transactions with multiple debits or credits and an optional posted date.
- As a user, I can correct an incorrectly recorded journal entry through subsequent entries without losing its original history.
- As a user, I can view a ledger account's balance and activity as of a particular transaction date.
- As a user, I can view my household's trial balance to verify that recorded accounting activity balances.

## 6. Scope decisions

Account balances are derived from journal postings rather than persisted on ledger accounts. USD is assumed throughout the application.

The chart of accounts and general ledger are not separate persisted entities. Each household has one chart of accounts and one general ledger represented by its accounts, entries, and postings.

Opening balances are represented by balanced entries establishing the initial financial position against opening equity, rather than earned revenue. Opening cash is designated OpeningBalance and treated as the initial reporting baseline, not period cash flow. Opening entries belong to initial setup; subsequent financial activity is not classified as opening balances.

Journal entries are recorded immediately after successful validation. Drafts, workflow status, formal reversal relationships, and dedicated correction logs are deferred. JournalPosting is a child entity and does not have an independent write repository or service.

TransactionDate is the default basis for accounting and reporting. PostedDate is optional institution metadata and is not the date on which accounting entries are persisted. PostedDate does not independently determine whether a cash flow occurred. Separate institution posting dates for the two sides of a transfer are deferred to ingestion and reconciliation.

Cash flow classification is retained at the posting level and supplied by the caller initially. Automated classification is deferred. Some cases, such as credit card payments covering different kinds of purchases, may require additional historical context. The cash designation is retained on ledger accounts so that cash movement can be distinguished from movement of other assets.

Accounting periods, period locking, formal closing entries, accrual schedules, recurring entries, account codes, automated account creation, and multicurrency accounting are excluded from the initial implementation. Financial statements themselves belong to Financial Reporting.

### Near-term extension: Parent ledger accounts

The need for an account hierarchy has been identified and explicitly prioritized for a subsequent iteration. It is deferred from the initial implementation, rather than dismissed as an indefinite enhancement.

A potential design is a nullable `ParentLedgerAccountId` referencing another LedgerAccount in the same household. This would allow accounts to be grouped into meaningful financial statement sections and expanded into individual accounts.

```text
Expenses (LedgerAccountType)
├── Food
│   ├── Groceries
│   └── Dining Out
└── Transportation
    ├── Fuel
    ├── Auto Insurance
    └── Maintenance
```

Expected user value: view summarized food or transportation spending, drill into individual expense accounts, and produce readable financial statements without maintaining duplicate classifications or manually summing individual accounts.

Before implementation, determine whether parent accounts can receive postings directly, how to prevent cycles, how to enforce household and account-type consistency, and how reporting rollups avoid double counting. No parent foreign key or hierarchy behavior is included in the initial schema. Revisit this extension shortly after the core ledger works, preferably before building the financial statements.

**Total domain footprint:**

- 3 entities
- 3 enums
- 12 domain invariants
- 7 initial user stories

## 7. Accounting examples

All amounts below are illustrative. Each row represents one posting; blank debit or credit cells indicate the opposite posting direction, not a zero-amount posting.

### Paycheck

| Ledger account | Debit | Credit | Cash flow category |
|---|---:|---:|---|
| Checking Cash | 3,300 | | Operating |
| Salary Revenue | | 3,300 | |
| **Total** | **3,300** | **3,300** | |

### Split purchase on a credit card

| Ledger account | Debit | Credit | Cash flow category |
|---|---:|---:|---|
| Legos Expense | 100 | | |
| Groceries Expense | 35 | | |
| Sales Tax Expense | 15 | | |
| Credit Card Payable | | 150 | |
| **Total** | **150** | **150** | |

One entry contains four postings. Sales tax is shown separately for illustration; it could instead be allocated to the underlying expenses. No cash flow occurs at purchase.

### Credit card payment

| Ledger account | Debit | Credit | Cash flow category |
|---|---:|---:|---|
| Credit Card Payable | 150 | | |
| Checking Cash | | 150 | Operating |
| **Total** | **150** | **150** | |

The payment settles the preceding operating expenses without recording them twice. Payments for mixed operating and investing purchases may need multiple cash postings.

### Checking-to-savings transfer

| Ledger account | Debit | Credit | Cash flow category |
|---|---:|---:|---|
| Savings Cash | 1,000 | | InternalTransfer |
| Checking Cash | | 1,000 | InternalTransfer |
| **Total** | **1,000** | **1,000** | |

### Car payment

| Ledger account | Debit | Credit | Cash flow category |
|---|---:|---:|---|
| Auto Loan Payable | 480 | | |
| Interest Expense | 50 | | |
| Checking Cash | | 480 | Financing |
| Checking Cash | | 50 | Operating |
| **Total** | **530** | **530** | |

Multiple postings may reference the same ledger account in a journal entry.

### Vehicle depreciation

| Ledger account | Debit | Credit | Cash flow category |
|---|---:|---:|---|
| Depreciation Expense | 200 | | |
| Accumulated Depreciation | | 200 | |
| **Total** | **200** | **200** | |

Accumulated Depreciation is an asset-type contra account. Depreciation reduces net income and net assets without affecting cash flow.

## 8. Financial statement foundation

| Statement | Underlying accounting data |
|---|---|
| Income Statement | Net revenue and expense postings within a date range. |
| Balance Sheet | Cumulative asset, liability, and equity balances, including accumulated net income because formal closing entries are deferred. |
| Cash Flow Statement | Cash and cash-equivalent postings grouped by operating, investing, and financing classifications, excluding internal transfers and treating opening balances as the initial baseline. |
| Statement of Retained Earnings / Changes in Equity | Beginning equity or accumulated earnings, period net income, and applicable direct equity movements. |

For a household, Statement of Changes in Equity may ultimately be the more appropriate name for the fourth statement because it can explain changes in net worth beyond earned income. The final report presentation and calculation conventions belong to Financial Reporting.
