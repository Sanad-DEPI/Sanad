# SANAD (SACMP)

![SANAD Roadmap](docs/infographic/sanad-roadmap.png)
[SANAD Presentation (PDF)](docs/presentation/SANAD_Presentation_EN_v4.pdf)

Smart Aid & Charity Management Platform — a charity management system planned for family registration and case management, identity validation, document verification, needs assessment and scoring, donations and payments, fund allocation, payout authorization and execution, notifications, reporting, and audit trails.

**Status:** all five modules are implemented end to end: family and case
management, document verification and scoring, donations and payments (including
guest giving and receipts), fund allocation and payouts, and notifications,
audit and the Manager dashboard. Frontend verification was deferred in the final
pass; backend build, unit tests, integration tests and SQL Server relational
tests pass.

**Language and direction:** SANAD is an Arabic platform. All approved user-facing
screens, labels, validation messages, empty/error/success states, navigation,
and accessibility text must support Arabic and use right-to-left (RTL) layout.
The backend must preserve UTF-8/Unicode text. Whether English or other languages
are also supported remains an unresolved localization decision; do not add
other-language requirements or translations without approval.

This README is the entry point for all developers and AI agents. Read
[`docs/integration/module-contracts.md`](docs/integration/module-contracts.md)
before implementing or reviewing a business feature. For any account,
registration, authorization, beneficiary-data, or financial workflow, also
read Sections 4–5 of
[`docs/requirements/requirements.md`](docs/requirements/requirements.md), the
authoritative source for roles and permission boundaries. Do not infer or
expand permissions; unresolved access remains denied until approved.

## What is implemented

### Backend
- .NET 10 (LTS) ASP.NET Core Web API in a Clean Architecture solution.
- ASP.NET Core Identity with eight recognized roles, SQL Server/EF Core, 15-minute JWT bearer tokens, refresh-token rotation, lockout, and rate-limited authentication endpoints.
- `POST /api/auth/login`, `/api/auth/register`, `/api/auth/refresh`, `/api/auth/logout`, protected `GET /api/me`, and role-protected authorization test endpoints.
- Consistent `ApiResponse<T>` envelope, global model-validation mapping, exception middleware, CORS, Swagger with JWT support, health check, and structured logging.
- EF Core migration `InitialIdentity` creates the ASP.NET Core Identity tables.
  At application startup, `IdentitySeeder` creates the eight role records and
  provisions the configured initial accounts.
- xUnit unit and integration tests for health, login, validation, authorization, and the reference `/api/me` feature.
- Module 1 family slice: `FAMILY` / `FAMILYMEMBER` persistence, encrypted PII
  handling with National ID hashing, Beneficiary family endpoints, approved
  Manager and Document Reviewer identity projections, and Manager
  deactivation/reactivation with a required reason. The related audit events
  are still pending Module 5 integration.
- Module 1 case slice: `CASE`, `CASESURVEY`, `CASESTATUSHISTORY`, and append-only
  `CASEAPPROVAL` persistence, role-scoped case APIs, and the approved
  `Draft -> PendingReview -> Verified -> Closed` workflow with same-case
  rejection correction/resubmission and family pause/resume.
- Module 2: document upload/verify/reject with audited reads, specific needs
  with Field Officer valuation, Document Reviewer partial-assistance decisions,
  and scoring from the active approved rule set with persisted inputs and
  version history.
- Module 3: donation checkout, Paymob/Fake payment webhooks with database
  idempotency, refunds and refund resolution, guest donations, donor and guest
  receipts (view/print, no PDF), and donation categories.
- Module 4: fund allocation with category matching, payout reservation,
  Manager -> Payout Auditor -> Treasurer workflow, consumed allocations,
  withdrawal release and retry, and closure reconciliation.
- Module 5: in-app notifications and email through the outbox with per-type
  email preferences, append-only audit trail, SuperAdmin staff administration,
  and the Manager dashboard summary at `GET /api/reports/dashboard`.
- Family and case endpoint integration tests cover identity projections,
  authorization, reason validation, deactivation/reactivation, one active case,
  ordered approvals, rejection resubmission, and role-scoped case reads. See the
  [Developer 1 handoff](docs/team/assignments/developer-1/README.md) for the
  detailed implementation and verification record.

### Frontend
- React + TypeScript + Vite app with Axios, React Router, and React Testing Library/Vitest.
- Login form with client-side validation and readable API errors.
- Auth context with an in-memory access token, protected layout, Manager role guard, access-denied and not-found handling, logout, dashboard, and Manager page.
- Responsive, accessible, professional-looking starter UI with loading, error, empty, and success states.

### Agent/tooling setup
- Shared `AGENTS.md`, `.agents/rules/`, and `.agents/skills/` are the source of truth.
- `.github/copilot-instructions.md` and path-specific instructions point at the real architecture.
- `opencode.jsonc` remains the OpenCode adapter for the shared rules/skills.

## Repository structure

- `backend/SANAD.sln` — six projects:
  - `src/SANAD.Domain` — entities, constants, domain rules; no dependencies.
  - `src/SANAD.Application` — DTOs, interfaces, use cases; depends on Domain only.
  - `src/SANAD.Infrastructure` — EF Core, Identity, JWT; depends on Application and Domain.
  - `src/SANAD.API` — controllers, middleware, DI, startup; composition only.
  - `tests/SANAD.UnitTests` — domain/application tests.
  - `tests/SANAD.IntegrationTests` — `WebApplicationFactory` endpoint tests.
- `frontend/` — Vite app; feature code under `src/features`, shared UI under `src/components`, API calls under `src/services`, router/setup under `src/app`.
- `docs/` — project overview, requirements, architecture, and decision records.
- `.agents/rules/` — git workflow and testing expectations.
- `.agents/skills/` — backend/frontend feature, code-review, and debugging workflows.
- `.github/` — Copilot adapters and issue templates.
- `opencode.jsonc` — OpenCode adapter.

## Planned development modules

The five modules below are logical ownership boundaries in one backend
application and one shared database. Module 1's `FAMILY`, `FAMILYMEMBER`,
`CASE`, `CASESURVEY`, `CASESTATUSHISTORY`, and `CASEAPPROVAL` backend slice has
been implemented; the family/case frontend and the other four modules remain
planned.

| Module | Ownership | Current implementation |
| --- | --- | --- |
| Identity & Case Management | `FAMILY`, `FAMILYMEMBER`, `CASE`, `CASESURVEY`, `CASESTATUSHISTORY`, `CASEAPPROVAL` | Implemented (backend and frontend) |
| Document Verification & Assessment | `DOCUMENT`, `SCORINGRULESET`, `SCORERESULT`, `SPECIFICNEED` | Implemented |
| Donations & Payments | `DONOR`, `DONATIONCATEGORY`, `DONATION`, `PAYMENTTRANSACTION` | Implemented, including guest giving |
| Fund Allocation & Payouts | `DONATIONALLOCATION`, `LEDGERENTRY`, `PAYOUT`, `PAYOUTAPPROVAL` | Implemented |
| Notifications, Reporting & Audit | `NOTIFICATIONOUTBOX`, `AUDITLOG` | Implemented; reporting is the Manager dashboard, not `REPORT` files |

The ownership is verified against
[`docs/architecture/sanad_erd.mermaid`](docs/architecture/sanad_erd.mermaid).
See the [module contracts](docs/integration/module-contracts.md) for the
complete ERD inventory, shared references, relationship cardinalities,
Identity decisions, integrity constraints, and remaining design questions.
The approved ERD links each Beneficiary Identity user to exactly one family
and represents guest donations without a Donor account or category. Both are
implemented. The `REPORT` table is not used: reporting is the live Manager
dashboard, and no report file is stored or downloaded.

## Module dependencies and shared data

Identity owns authentication users, roles, and user-role relationships through
`AspNetUsers`, `AspNetRoles`, and `AspNetUserRoles`. Do not create duplicate
authentication tables. Verified cross-module references include `CASE` from Modules 1, 2, and 4,
`SPECIFICNEED` from Module 2 to Module 4, and `DONATION` from Module 3 to
Module 4. Module 4 owns `PAYOUT` and `LEDGERENTRY`; `NOTIFICATIONOUTBOX`
preserves delivery status/history and supports exactly one corresponding
donation, payout, case, or specific-need reference selected by notification
type; unrelated references are null and `MonthlyReminder` has none. Identity
`USER` is referenced throughout the modules.
Identity and all Identity foreign keys use string keys; business entities use
GUID keys. The shared database and agreed contracts do not imply five services
or five databases. Allocation same-case validation, ledger reference
constraints, notification type validation, audit immutability, and selective
soft deletion are defined in the
[module contracts](docs/integration/module-contracts.md).

The owning developer controls an entity's implementation and configuration.
Consumers must use the agreed entity/contract and coordinate changes with its
owner instead of duplicating or independently reshaping it.

Approved identity-data reads are limited to the scopes in
[`docs/requirements/requirements.md`](docs/requirements/requirements.md)
Section 4: Manager may read the family identity profile under Section 4.2, and
Document Reviewer may read the same identity fields only for National ID and
document verification under Section 4.3. Both exclude
`PrimaryBeneficiaryUserId` and `NationalIdHash`; Document Reviewer must also not
receive needs, scoring/ranking, financial, allocation, payout, or unrelated case
data. These reads require `AUDITLOG` events once Module 5 implements them.

## Standard development workflow

For backend work, follow **Analyze → Domain → Application → Infrastructure →
API → Testing → Review** and the dependency rules in
[`backend/AGENTS.md`](backend/AGENTS.md). Only create the layers a feature
needs. Frontend work follows the existing React structure, shared Axios client,
auth context, and accessible loading/error/success states.

Database work uses one SQL Server database, one shared `AppDbContext`, one
coordinated EF Core migration history, and one shared model snapshot. Developers
own feature-branch migrations required by their module and apply them in order
to their own local SQL Server. They must reconcile migration and snapshot
conflicts with the project lead rather than overwriting or deleting another
developer's work. The project lead reviews migration operations, snapshot
consistency, sequential applicability, integrity, security, privacy, tests,
and Clean Architecture compliance before integrated database updates. See the
[database workflow](docs/integration/module-contracts.md#database-and-migrations).

## Branch and pull request workflow

Use `main` as the stable release branch, `develop` as the shared integration
branch, and short-lived `feature/*` branches for module work. Do not push
directly to `develop` or `main`. Before opening a PR, merge the latest
`develop` into the feature branch, resolve code/migration/snapshot conflicts,
apply migrations to the local SQL Server, and run relevant tests. Open the PR
against `develop`; promote only tested stable releases to `main`. PRs must
confirm ownership, architecture, tests, database coordination, API contract
changes, and no unrelated modifications.

## Agreed technology

- Backend: .NET 10 (LTS), ASP.NET Core Web API, Clean Architecture.
- Frontend: React + TypeScript + Vite, Axios, React Router.
- Data: SQL Server with EF Core; ASP.NET Core Identity + JWT.
- Repository: monorepo with two independently runnable applications.

## Prerequisites

- .NET 10 SDK. The machine-local verification used .NET SDK `10.0.404`; the older `9.0.316` system SDK cannot build `net10.0`.
- SQL Server reachable from the API. The `appsettings.json` default uses local Windows integrated authentication with `TrustServerCertificate=True`.
- Node.js 22+ and npm (verification used Node `v22.20.0`, npm `10.9.3`).

## Configuration

### Backend

`backend/.env.example` is a reference checklist, **not** something ASP.NET Core loads automatically. Export the values in your shell, use `dotnet user-secrets`, or use an ignored `appsettings.Local.json`.

The API intentionally has no JWT secret in source control and fails fast if `Jwt__Secret` is missing. Example PowerShell session setup:

```powershell
$env:Jwt__Secret = 'replace-with-a-random-secret-at-least-32-characters-long'
$env:ConnectionStrings__Default = 'Server=localhost;Database=SANAD;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true'

# Required in all environments: provision the initial SuperAdmin.
$env:Seed__SuperAdminEmail = 'admin@example.test'
$env:Seed__SuperAdminPassword = 'REPLACE_WITH_A_SECURE_PASSWORD_123'

# Optional, Development only: creates an initial Manager on startup.
$env:Seed__ManagerEmail = 'manager@example.test'
$env:Seed__ManagerPassword = 'REPLACE_WITH_LOCAL_DEV_PASSWORD_123'
```

Use .NET User Secrets in development or environment variables/a secure secret
manager in deployment; do not commit real credentials. The shown values are
placeholders only.

For development, store secrets with .NET User Secrets instead of shell history
or committed files:

```powershell
dotnet user-secrets set "Jwt:Secret" "<random-secret-at-least-32-bytes>" --project backend/src/SANAD.API
dotnet user-secrets set "Seed:SuperAdminEmail" "<initial-admin-email>" --project backend/src/SANAD.API
dotnet user-secrets set "Seed:SuperAdminPassword" "<unique-password>" --project backend/src/SANAD.API
```

The database migration and application seeding are separate operations:
`InitialIdentity` creates the Identity schema, while `IdentitySeeder` runs at
API startup to ensure all eight roles and provision the configured SuperAdmin.
Seeding never resets an existing password. If the configured account already
exists without roles, startup fails and requires manual verification before
role assignment. The optional Manager seed is Development-only. Public
registration accepts only Donor or Beneficiary. Donor email verification is
deferred from the MVP: unconfirmed Donor accounts may sign in, but their email
must not be treated as verified identity or recovery information. Email
delivery remains needed for approved receipts and notifications; the provider
is unselected. Super Admin staff-management APIs support listing, creating,
role changes, and activation/deactivation in Development. They do not assign
SuperAdmin or convert public accounts, and never return passwords. Inactive
accounts cannot log in or refresh; already-issued access tokens remain valid
until expiry. Mutations return HTTP 503 outside Development until Module 5's
durable audit writer is integrated, and they must not be released before then.
Expired refresh-token records are cleaned at startup and once daily afterward.

Apply the Identity migration before starting the API for the first time. This
command creates the database tables; it does not create role or user records:

```bash
dotnet ef database update --project backend/src/SANAD.Infrastructure --startup-project backend/src/SANAD.API
```

After migration, start the API with the required SuperAdmin credentials
configured. Application startup then runs `IdentitySeeder` to create the role
records and provision the initial account.

### Frontend

Copy the environment template and adjust it only if the API runs elsewhere:

```powershell
Copy-Item frontend/.env.example frontend/.env
```

`VITE_API_URL` defaults to `http://localhost:5045/api` when the file is absent. Vite embeds `VITE_*` values into browser bundles, so never put secrets there.

## Run locally

Backend (Swagger at `http://localhost:5045/swagger`, health at `http://localhost:5045/health`):

```bash
dotnet run --project backend/src/SANAD.API
```

Frontend (Vite dev server at `http://localhost:5173`):

```bash
cd frontend
npm install
npm run dev
```

Sign in with an account configured for the frontend. The Manager home page
(`/manager`) shows the live dashboard summary with period filters. A guest can
donate at `/donate/guest` and open the receipt with the token issued at
checkout.

## API surface

| Method | Path | Access | Purpose |
| --- | --- | --- | --- |
| `GET` | `/health` | Anonymous | Liveness check (plain response, not `ApiResponse<T>`) |
| `POST` | `/api/auth/login` | Anonymous, rate-limited | Returns a 15-minute JWT, refresh token, and user's roles |
| `POST` | `/api/auth/register` | Anonymous, rate-limited | Creates a Donor or Beneficiary account only |
| `POST` | `/api/auth/refresh` | Anonymous, rate-limited | Rotates a one-time refresh token |
| `POST` | `/api/auth/logout` | Anonymous, rate-limited | Revokes the supplied refresh token |
| `GET` | `/api/me` | Authenticated | Reference feature: current user profile |
| `GET` | `/api/families/me` | Beneficiary | Read own family profile |
| `POST` | `/api/families` | Beneficiary | Register a family and members |
| `POST` | `/api/families/me/members` | Beneficiary | Add a member to own family |
| `GET` | `/api/families/{id}` | Owning Beneficiary, Document Reviewer, Manager | Read a family identity profile within the approved role scope |
| `GET` | `/api/families` | Manager, Document Reviewer | Read paginated active-family summaries |
| `PATCH` | `/api/families/{id}/deactivate` | Manager | Deactivate a family with a required reason |
| `PATCH` | `/api/families/{id}/reactivate` | Manager | Reactivate a family |
| `POST` | `/api/cases` | Beneficiary | Create a Draft case with a complete survey |
| `GET` | `/api/cases/me` | Beneficiary | Read own family's cases |
| `GET` | `/api/cases` | Manager, DocumentReviewer, FieldOfficer | Read role-scoped case queue |
| `GET` | `/api/cases/{id}` | Owning Beneficiary, Manager, role-scoped staff | Read one case within the approved projection |
| `POST` | `/api/cases/{id}/submit` | Beneficiary | Submit a complete Draft case |
| `PUT` | `/api/cases/{id}/survey` | Beneficiary (Draft), FieldOfficer (PendingReview) | Edit survey before field-assessment approval |
| `POST` | `/api/cases/{id}/approvals` | FieldOfficer, DocumentReviewer, Manager | Record ordered approval/rejection step |
| `POST` | `/api/cases/{id}/return-to-draft` | Beneficiary | Return a Rejected case to Draft for correction |
| `POST` | `/api/cases/{id}/withdraw` | Beneficiary | Withdraw a submitted case before payout |
| `POST` | `/api/documents/cases/{caseId}` | Beneficiary | Upload one proof document (PDF/JPG/PNG) |
| `GET` | `/api/documents/cases/{caseId}` | Beneficiary, Manager, Document Reviewer | List case documents within the role scope |
| `POST` | `/api/documents/{id}/verify` | Document Reviewer | Verify a document |
| `POST` | `/api/documents/{id}/reject` | Document Reviewer | Reject a document with a reason |
| `GET` | `/api/documents/{id}/file` | Beneficiary, Manager, Document Reviewer | Read a document file; each view is audited |
| `POST` | `/api/needs/cases/{caseId}` | Field Officer | Create and price a specific need |
| `GET` | `/api/needs/cases/{caseId}` | Field Officer | List case needs with financial fields |
| `GET` | `/api/needs/cases/{caseId}/review` | Document Reviewer | Need view without price, funded amount or status |
| `PUT` | `/api/needs/{id}/partial-assistance` | Document Reviewer | Record partial-assistance suitability and reason |
| `POST` | `/api/scoring/cases/{caseId}/calculate` | Manager | Calculate and persist a case score |
| `GET` | `/api/scoring/cases/{caseId}/latest` | Manager | Read the latest score result |
| `GET` | `/api/scoring/rule-sets` | Manager, Auditor | List rule-set versions |
| `POST` | `/api/scoring/rule-sets` | Manager | Create a Draft rule set |
| `PUT` | `/api/scoring/rule-sets/{id}` | Manager | Edit a Draft rule set |
| `POST` | `/api/scoring/rule-sets/{id}/review` | Auditor | Record the review outcome |
| `POST` | `/api/scoring/rule-sets/{id}/approve` | Manager | Approve a reviewed rule set |
| `POST` | `/api/scoring/rule-sets/{id}/activate` | Manager | Activate the approved rule set |
| `GET` | `/api/scoring/rule-sets/active` | Manager, Auditor | Read the active rule set |
| `GET` | `/api/donation-categories` | Authenticated | List active categories |
| `POST` | `/api/donations` | Donor | Start a checkout for a category donation |
| `POST` | `/api/donations/guest` | Anonymous | Start a general-fund guest checkout; returns a one-time receipt token |
| `GET` | `/api/donations/mine` | Donor | List own donations |
| `GET` | `/api/donations/{id}/receipt` | Donor | Read own receipt (owner only) |
| `GET` | `/api/donations/guest/{id}/receipt?token=` | Anonymous | Read a guest receipt with its token |
| `GET` | `/api/donations` | Manager, Treasurer | List all donations |
| `POST` | `/api/donations/{id}/refund` | Manager | Request a gateway refund |
| `POST` | `/api/donations/{id}/refund/resolve` | Manager, Treasurer | Resolve an uncertain refund outcome |
| `POST` | `/api/payments/webhook` | Anonymous, HMAC-verified | Process a gateway webhook idempotently |
| `POST` | `/api/dev/payments/simulate` | Donor, Development only | Simulate a gateway result |
| `POST` | `/api/allocations/run` | Manager | Run allocation over confirmed donations and eligible cases |
| `GET` | `/api/allocations` | Manager | List allocations |
| `POST` | `/api/allocations/cases/{caseId}/release` | Manager | Retry the release of outstanding allocations for a withdrawn case |
| `POST` | `/api/need-purchases/needs/{needId}` | Manager | Request a purchase against a funded need |
| `POST` | `/api/need-purchases/{purchaseId}/complete` | Treasurer | Complete a purchase and consume allocations |
| `POST` | `/api/payouts` | Manager | Request a payout for a verified, scored case |
| `GET` | `/api/payouts` | Manager, Payout Auditor, Treasurer | List payouts |
| `GET` | `/api/payouts/{id}` | Manager, Payout Auditor, Treasurer | Read one payout and its approvals |
| `POST` | `/api/payouts/{id}/authorize` | Manager | Authorize or re-authorize a payout |
| `POST` | `/api/payouts/{id}/audit/approve` | Payout Auditor | Approve the audit step |
| `POST` | `/api/payouts/{id}/audit/return` | Payout Auditor | Return a payout with a reason |
| `POST` | `/api/payouts/{id}/execute` | Treasurer | Execute an audit-approved payout |
| `POST` | `/api/payouts/{id}/fail` | Treasurer | Record a failed execution |
| `POST` | `/api/payouts/{id}/retry` | Treasurer | Retry the same audited payout |
| `POST` | `/api/payouts/{id}/reconcile-closure` | Manager | Retry only the case-closure step of an executed final payout |
| `GET` | `/api/notifications` | Any authenticated user | Read own inbox |
| `GET` | `/api/notifications/unread-count` | Any authenticated user | Read own unread count |
| `POST` | `/api/notifications/{id}/read` | Any authenticated user | Mark one own notification read |
| `POST` | `/api/notifications/read-all` | Any authenticated user | Mark all own notifications read |
| `GET` | `/api/notifications/preferences` | Any authenticated user | Read own per-type email preferences |
| `PUT` | `/api/notifications/preferences` | Any authenticated user | Update own per-type email preferences |
| `GET` | `/api/admin/audit-logs` | Manager, Auditor | Query the append-only audit trail |
| `GET` | `/api/reports/dashboard` | Manager | Live dashboard summary with optional `from`/`to` UTC period |
| `GET` | `/api/admin/staff` | SuperAdmin | List staff accounts |
| `POST` | `/api/admin/staff` | SuperAdmin, Development only | Create a staff account with an approved role |
| `PUT` | `/api/admin/staff/{userId}/role` | SuperAdmin, Development only | Change an existing staff role |
| `PUT` | `/api/admin/staff/{userId}/activation` | SuperAdmin, Development only | Activate or deactivate a staff account |
| `GET` | `/api/test/authenticated` | Authenticated | Confirms JWT authentication |
| `GET` | `/api/test/manager` | Manager | Confirms Manager-role authorization |
| `GET` | `/api/test/staff-administration` | SuperAdmin | Confirms staff-administration policy authorization |

## Token storage decision

The API now issues and rotates refresh tokens. The React client still stores
only the access token in memory and does not yet call the refresh or logout
endpoints; a page reload returns the user to `/login`. Frontend route guards
improve UX only — every protected API call is authorized by the backend. A
`401` response clears auth state and redirects the user to login.

## Verification commands

```bash
dotnet build backend/SANAD.sln -c Release
dotnet test backend/SANAD.sln -c Release
npm --prefix frontend run build
npm --prefix frontend test -- --run
npm --prefix frontend run lint
```

Test layers:

- **Unit tests** (`SANAD.UnitTests`) cover domain rules, scoring, allocation
  planning, and application services with fakes.
- **Integration tests** (`SANAD.IntegrationTests`) use EF Core InMemory and
  `WebApplicationFactory` for endpoints, authentication, authorization,
  workflows, and the Swagger document.
- **SQL Server relational tests** (`SqlServerRelationalTests`) create an
  isolated LocalDB database with a GUID name from the real migrations, then
  verify the guest-donation check constraint, the one-active-case filtered
  index, webhook idempotency, and transaction rollback. They skip when LocalDB
  is not installed and never touch an existing database.

Check for pending model changes after changing the EF model:

```bash
dotnet ef migrations has-pending-model-changes --project backend/src/SANAD.Infrastructure --startup-project backend/src/SANAD.API
```

## Documentation

- `docs/project-overview.md` — scope, constraints, and current status.
- `docs/architecture/foundation.md` — implemented architecture and request flows.
- `docs/integration/module-contracts.md` — module ownership, shared references,
  migration coordination, workflows, and unresolved decisions.
- `docs/team/README.md` — official Developer 1–5 assignments and coordination
  guide.
- `docs/decisions/ADR-001-dotnet-10-lts.md` — framework/package decision.
- `docs/requirements/requirements.md` — detailed requirements and authoritative
  account registration, role, privacy, and workflow decisions.
- `docs/decisions/ADR-template.md` — template for future decisions.

## AI agent setup

- `AGENTS.md` at the root and in `backend/` / `frontend/` is the shared source of truth.
- Copilot: `.github/copilot-instructions.md` plus `.github/instructions/*.instructions.md`.
- OpenCode: `AGENTS.md` discovery plus `opencode.jsonc`; skills in `.agents/skills/`.
- Antigravity: root `AGENTS.md`, `.agents/rules/`, and `.agents/skills/`.

## Scope boundary

Do not add microservices, a second database, PDF report files, SMS delivery, or
notification template administration without an explicit request and design
decision. Authorization, validation, privacy, and auditability remain backend
responsibilities. Before implementation, compare all role-specific actions and
data fields with the approved requirements; do not expand permissions or treat
current behavior as the target.
