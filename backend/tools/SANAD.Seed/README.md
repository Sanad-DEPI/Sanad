# SANAD.Seed — demo data seeder

A hand-run console tool that fills a **local** database with demo data showing every role, every entity state and complete workflows (scenarios C01–C28, donations, payouts, needs, rule sets, notifications). All data is created **through the Application services** — the seeder never writes statuses, ledger entries, scores or history directly in the database.

> **Local development only.** The seeder refuses to run in Production or against a non-local SQL Server. Demo passwords are fixed and committed on purpose (team-approved exception for local demo accounts only); they must never be used on a deployed system. `SEED_REPORT.md` (run output) is git-ignored; `DEMO_ACCOUNTS.md` is committed and generated from the same account list the seeder uses.

## Setup

1. Local SQL Server with a database (default `SANAD` on `localhost`, trusted connection) — same connection string the API uses (`ConnectionStrings:Default` in `backend/src/SANAD.API/appsettings.json`).
2. A JWT secret of at least 32 bytes available the same way the API gets it (user secrets, environment variables, or `appsettings.Development.json` locally). The seeder reads the API's config files and refuses to run without a valid secret.
3. Optional: `Seed:SuperAdminEmail` / `Seed:SuperAdminPassword` for the API — set them to `superadmin@sanad.com` / `SuperAdmin@2026` locally so the API and seeder agree. (The seeder seeds the SuperAdmin itself with the same values.)
4. Encryption keys: none needed — the API's development fallback key is used consistently by both.

The seeder uses the same connection string, encryption keys and document storage root as the API (`Storage:DocumentsRoot`, default `sanad-files/` next to the API project). Fake gateway and mock email only — Paymob is never called.

## Run

```bash
dotnet run --project backend/tools/SANAD.Seed -c Release
```

- First run: creates roles/accounts, scoring rule sets (active, draft, rejected, awaiting review), families/cases/documents (C01–C28 + N01), donations, allocation, purchases, payouts, pauses, withdrawals, refunds and notifications.
- Second run without `--reset`: detects the seeded database and adds nothing (`SKIP` row in the report).
- Output: `SEED_REPORT.md` next to the tool (and printed summary) with scenario code, login email, expected state, actual state, reached or not. Exit code 1 if any scenario was not reached.
- `--docs-root <path>` overrides the document storage root.
- `--connection` overrides the connection string (still must be local).

## Reset

```bash
dotnet run --project backend/tools/SANAD.Seed -c Release -- --reset
```

`--reset` drops, migrates and re-seeds the database. It requires typing the exact database name at the prompt. Demo accounts, `DEMO_ACCOUNTS.md` and reset database are all local-only — never point this at a shared or production database.

## Timing notes

- Pending donations expire after 30 minutes; queued notifications are sent by the API's worker. **Re-seed shortly before a demo** so the Pending donation and Queued notification are live.
- The seeder drives a controllable clock, so historic dates (waiting-time priority, 30-day payout spacing) are reproducible.

## Demo walkthrough per role

| Role | Log in as | Try this |
| --- | --- | --- |
| SuperAdmin | `superadmin@sanad.com` | Create staff, change a role, deactivate an account (`auditor2` starts deactivated). |
| Manager | `manager@sanad.com` | Eligibility queue (C11), override (C13-style), pause a family (C15/C16), create+authorize payouts (N01 Requested), request a purchase, refund, dashboard. |
| DocumentReviewer | `reviewer@sanad.com` | Verify/reject documents (C05 replacement, C04 queue), set partial assistance on needs. |
| FieldOfficer | `officer@sanad.com` | Assess C03 without identity data, add specific needs (PendingReview cases). |
| PayoutAuditor | `payout.auditor@sanad.com` | Approve/return the Authorized payout (C12). |
| Treasurer | `treasurer@sanad.com` | Execute the AuditApproved payout (N01), fail/retry (its queue), complete the requested purchase. |
| Auditor | `auditor@sanad.com` | Review the draft/awaiting rule sets, read the audit log. |
| Donor | `donor1@sanad.com` | Donate by category (General/Education/Health), history, receipts; see the refunded and RefundReview donations. |
| Beneficiary | `family01@sanad.com` … | Onboard (register a family), submit C02, correct C09, withdraw, track case status. |
| Guest | — | Donate to the general fund from the public page. |

Every staff queue has at least one item waiting so each action can be performed live.

## Known states the code cannot produce (reported, not forced)

- **Rule set "awaiting approval"**: an Approved Auditor review activates immediately in code; there is no separate Manager approve/activate step. The seeder creates the reachable states (active / draft / rejected / awaiting review) and reports the mapping.
- **Document `PendingReview`**: `UploadAsync` always creates documents as `Draft`; no service transitions them to `PendingReview`. Seeded uploads are `Draft`, then `Verified`/`Rejected` through the service.
- **Need `Closed`**: no code path sets `NeedStatus.Closed` (only Open → Funded → Purchased).
- **Donation `RefundPending`**: transient inside `RefundAsync` (marked, saved, immediately resolved by the gateway call); not observable after the call returns.
- **Payout needing reconciliation**: only reachable if closing the case after a final payout fails; not producible on a normal run.
- **C25 — Withdrawn while Paused**: unreachable in code. Deactivating a family soft-deletes it, while `CaseService.IsBeneficiaryOwnerAsync` loads the family through a filtered repository, so `WithdrawCaseAsync` always returns "not authorized" for a paused case. The case stays `Paused`; reported, not forced.

These are reported in `SEED_REPORT.md` with reasons instead of being forced into the database.
