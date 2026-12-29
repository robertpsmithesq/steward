# Household & Identity

## Purpose

Establish who is using the application, which financial environment they're operating within, and what access they have to it. This domain should know virtually nothing about finances themselves.

## 1. Entities

### User

Represents an individual who uses the application.

| Property | Type | Notes |
|---|---|---|
| Id | Guid | Primary key |
| Email | string | Unique |
| DisplayName | string | |
| CreatedAt | DateTimeOffset | |

### Household

Represents an independent financial environment. A household could represent an individual, a family, or simply a sandbox for testing.

| Property | Type | Notes |
|---|---|---|
| Id | Guid | Primary key |
| Name | string | |
| CreatedAt | DateTimeOffset | |

### HouseholdMember

Represents a user's membership within a household. This allows a user to participate in multiple households without duplicating their identity.

| Property | Type | Notes |
|---|---|---|
| Id | Guid | Primary key |
| HouseholdId | Guid | Foreign key |
| UserId | Guid | Foreign key |
| Role | HouseholdRole | Enum |
| CreatedAt | DateTimeOffset | |

### HouseholdRole (enum)

| Value | Responsibility |
|---|---|
| Owner | Full household control |
| Member | Access to household financial data and operations |

Granular permissions and a dedicated role entity are out of scope.

## 2. Entity relationship diagram

```mermaid
erDiagram
    User ||--o{ HouseholdMember : "has memberships"
    Household ||--|{ HouseholdMember : "has members"

    User {
        Guid Id PK
        string Email UK
        string DisplayName
        DateTimeOffset CreatedAt
    }

    Household {
        Guid Id PK
        string Name
        DateTimeOffset CreatedAt
    }

    HouseholdMember {
        Guid Id PK
        Guid HouseholdId FK
        Guid UserId FK
        HouseholdRole Role
        DateTimeOffset CreatedAt
    }
```

Users and households have a many-to-many relationship through HouseholdMember.

## 3. Domain invariants

- A household must have at least one owner.
- A user cannot be a member of the same household twice.
- A household's last owner cannot leave without transferring ownership or deleting the household.
- A user must be a member of a household to access its data.
- Financial data belongs to a household, not an individual user.

Financial ownership establishes the tenancy boundary for every subsequent financial domain.

## 4. Ubiquitous language

| Term | Meaning |
|---|---|
| User | An individual operating the application. |
| Household | An isolated financial environment. |
| Member | A user participating in a household. |
| Owner | A member responsible for administering a household. |

## 5. Initial user stories

- As a user, I can create a household to manage my finances.
- As a user, I can create multiple households to maintain independent financial environments.
- As a user, I can switch between my households.
- As a user, I cannot access financial data belonging to households of which I am not a member.

## 6. Scope decisions

Authentication credentials, invitations, granular permissions, preferences, subscriptions, audit logs, and soft deletion are excluded. Authentication will need to be addressed at the implementation level, potentially through ASP.NET Core Identity or an external identity provider, but it does not need to dictate this domain model yet.

Multiple owners are permitted, and households are the financial reporting boundary.

**Total domain footprint:**

- 3 entities
- 1 enum
- 5 domain invariants
- 4 initial user stories

Additional complexity is deferred until another domain or a concrete user story requires it.
