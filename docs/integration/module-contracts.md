# SANAD Module Contracts

This document is the coordination point for the five planned business modules. It
defines logical ownership inside one backend application and one shared database.
It does not create modules, entities, migrations, or business rules.

## Current implementation status

The repository currently contains the authentication foundation, the
`CurrentUser` reference feature, and the Module 1
`FAMILY`/`FAMILYMEMBER`/`CASE`/`CASESURVEY`/`CASESTATUSHISTORY`/`CASEAPPROVAL`
backend slices, including Manager deactivation/reactivation and the approved
case workflow. Module 1's family/case frontend, final-payout closure
integration, Module 5 audit integration, and the remaining business-module
entities and workflows are not implemented. Shared Identity staff-
administration APIs are implemented for Development; mutations return HTTP 503
outside Development until the Module 5 audit writer is integrated. The ERD at
[`../architecture/sanad_erd.mermaid`](../architecture/sanad_erd.mermaid) is the
source for the entity, attribute, key, relationship, and status information
recorded below.

## Logical ownership

| Module | Owner scope | Entities |
| --- | --- | --- |
| 1. Identity & Case Management | Family registration, family members, case creation, identity validation, case lifecycle, and append-only approvals | `FAMILY`, `FAMILYMEMBER`, `CASE`, `CASESURVEY`, `CASESTATUSHISTORY`, `CASEAPPROVAL` |
| 2. Document Verification & Assessment | Document management, verification, assessment, scoring, priority, and specific needs | `DOCUMENT`, `SCORINGRULESET`, `SCORERESULT`, `SPECIFICNEED` |
| 3. Donations & Payments | Donor business information, donations, payment integration, and payment confirmation | `DONOR`, `DONATIONCATEGORY`, `DONATION`, `PAYMENTTRANSACTION` |
| 4. Fund Allocation & Payouts | Fund allocation, financial records, payout authorization, review, and execution | `DONATIONALLOCATION`, `LEDGERENTRY`, `PAYOUT`, `PAYOUTAPPROVAL` |
| 5. Notifications, Reporting & Audit | Notifications, delivery retries, reports, and audit records | `NOTIFICATIONOUTBOX`, `REPORT`, `AUDITLOG` |

These ownership assignments cover every business entity in the ERD. `USER`,
`ROLE`, and `USERROLE` are shared authentication infrastructure owned by the
existing Identity foundation, not duplicate business-module entities. These are
ownership boundaries within the same application, not separate applications,
services, or databases.

### Shared Identity staff administration and audit handoff

Staff administration is a cross-cutting Identity-foundation responsibility,
not an additional business module.
Only Super Admin may create staff accounts, assign or change staff roles, and
activate or deactivate staff accounts. These operations do not grant Super
Admin access to beneficiary, case, document, donation, allocation, or payout
data.

For the current Development-only MVP staff-administration API:

- Each staff account has exactly one assigned staff role from `Manager`,
  `DocumentReviewer`, `FieldOfficer`, `PayoutAuditor`, or `Treasurer`.
- These APIs must not assign `SuperAdmin` or convert a public `Donor` or
  `Beneficiary` account into a staff account. The initial Super Admin remains
  provisioned through secure seeding.
- Super Admin supplies the initial staff password and communicates it securely
  outside the application. No invitation-email workflow is part of this MVP
  scope. A forced password change is not required in this MVP. Passwords and
  credentials must never be returned, logged, or audited.
- Staff account activation state uses the Identity user's `IsActive` field.
  New staff accounts are active by default. Inactive accounts cannot log in or
  refresh tokens; previously issued access tokens remain usable until expiry
  (at most 15 minutes).
- Role changes are reflected in newly issued tokens; previously issued access
  tokens remain valid until expiry.

The current Development API shapes are:

| Method | Path | Purpose |
| --- | --- | --- |
| `GET` | `/api/admin/staff` | List staff accounts |
| `POST` | `/api/admin/staff` | Create a staff account with email, initial password, and one approved role |
| `PUT` | `/api/admin/staff/{userId}/role` | Change an existing staff account's role |
| `PUT` | `/api/admin/staff/{userId}/activation` | Activate or deactivate an existing staff account |

All routes require Super Admin authorization. Responses contain only Identity
user ID, email, staff role, and active state; never the password. Public
Donor/Beneficiary accounts and the Super Admin account cannot be changed by
these routes.

FR-ROLE-12 requires immutable audit records for staff account creation, role
changes, activation, and deactivation. Module 5 owns `AUDITLOG` and its durable
writer. Developer 5's audit integration is a prerequisite for enabling these
mutations outside Development or releasing them.
Coordinate these events with Developer 5 at the end of Module 5:

| Action | `AUDITLOG.EntityName` | `AUDITLOG.EntityId` | `OldValue` / `NewValue` |
| --- | --- | --- | --- |
| `StaffAccountCreated` | `IdentityUser` | Target Identity user ID | `null` / assigned staff role |
| `StaffRoleChanged` | `IdentityUser` | Target Identity user ID | Previous / new staff role |
| `StaffActivated` | `IdentityUser` | Target Identity user ID | `false` / `true` |
| `StaffDeactivated` | `IdentityUser` | Target Identity user ID | `true` / `false` |

For each event, `AUDITLOG.UserId` is the authenticated Super Admin actor and
`At` is the event time. Do not include email addresses, passwords, tokens, or
other credentials in audit values. Durable audit emission remains unimplemented
pending this integration.

## ERD-verified entities and attributes

The following inventory preserves the ERD names, keys, foreign keys, and
declared attributes. `nullable` is recorded where the ERD explicitly marks a
foreign key as nullable; absence of that marker means the ERD declares the
relationship as required.

| Entity | Primary key | Foreign keys | Other attributes and constraints |
| --- | --- | --- | --- |
| `USER` | `Id` (`string`, Identity) | — | `Email` (`string`, unique), `PhoneNumber`, `FullName`, `IsActive`, `CreatedAt` |
| `ROLE` | `Id` (`string`, Identity) | — | `Name` (`string`, unique; approved roles: `SuperAdmin`, `Manager`, `PayoutAuditor`, `Treasurer`, `DocumentReviewer`, `FieldOfficer`, `Auditor`, `Donor`, `Beneficiary`) |
| `USERROLE` | `UserId` + `RoleId` (`string`) | `UserId` → `USER`, `RoleId` → `ROLE` | Composite PK |
| `DONOR` | `Id` (`guid`) | `UserId` → `USER` (`string`, unique), `DeletedById` → `USER` (`string`, nullable) | `PreferredChannel`, `OptOutNonEssential`, `IsDeleted`, `DeletedAt` (nullable) |
| `FAMILY` | `Id` (`guid`) | `PrimaryBeneficiaryUserId` → `USER` (`string`, required, unique); `DeletedById` → `USER` (`string`, nullable) | `HeadFullNameEnc`, `AddressEnc`, `PhoneEnc`, `Governorate`, `CreatedAt`, `IsDeleted`, `DeletedAt` (nullable), `DeactivationReason` (`string`, nullable; required by application validation on deactivation, max 500; cleared on reactivation in the current implementation); exactly one primary Beneficiary account |
| `FAMILYMEMBER` | `Id` (`guid`) | `FamilyId` → `FAMILY`, `DeletedById` → `USER` (`string`, nullable) | `FullNameEnc`, `NationalIdEnc`, `NationalIdHash` (unique), `BirthDate`, `Gender`, `Relation`, `IsProvider`, `IsDeleted`, `DeletedAt` (nullable) |
| `CASE` | `Id` (`guid`; anonymous Case ID) | `FamilyId` → `FAMILY`, `CreatedByUserId` → `USER` (`string`, required), `DeletedById` → `USER` (`string`, nullable) | `Status` (seven approved values: `Draft`, `PendingReview`, `Verified`, `Rejected`, `Paused`, `Withdrawn`, `Closed`), `SubmittedAt` (nullable until submission), `VerifiedAt`, `PausedDays`, `IsDeleted`, `DeletedAt` (nullable); active statuses are `Draft`, `PendingReview`, `Verified`, `Rejected`, `Paused` |
| `CASESURVEY` | `CaseId` (`guid`) | `CaseId` → `CASE` | `MonthlyIncome`, `MonthlyRent`, `FamilySize`, `HousingType` (three ERD values), `ProviderStatus`, `ChildrenUnder6`, `ChronicIllnessCount`, `DisabilitySeverity`, `MonthlyMedicalSpend`, `SchoolAgeChildren`, `ChildrenInSchool`, `HomeCondition`; complete survey required at submission; Beneficiary edits in `Draft`, Field Officer edits in `PendingReview` before `FieldAssessment` approval |
| `DOCUMENT` | `Id` (`guid`) | `CaseId` → `CASE`, `UploadedById` → `USER` (`string`), `DeletedById` → `USER` (`string`, nullable) | `Type` (five ERD values), `FilePath`, `FileHash`, `UploadedAt`, `IsDeleted`, `DeletedAt` (nullable) |
| `CASESTATUSHISTORY` | `Id` (`guid`) | `CaseId` → `CASE`, `ReviewerId` → `USER` (`string`; records the transition actor) | `FromStatus`, `ToStatus`, `Reason`, `ChangedAt`; immutable historical record |
| `CASEAPPROVAL` | `Id` (`guid`) | `CaseId` → `CASE`, `ActorId` → `USER` (`string`) | `Step` (`FieldAssessment`, `DocumentVerification`, `Eligibility`), `Decision` (`Approved`, `Rejected`), nullable `Comment`, `DecidedAt`; append-only decision history, separate from status history |
| `SCORINGRULESET` | `Id` (`guid`) | `CreatedById` → `USER` (`string`), `ReviewedById` → `USER` (`string`, nullable), `ApprovedById` → `USER` (`string`, nullable), `ActivatedById` → `USER` (`string`, nullable) | `Version` (unique), `WeightFinancial`, `WeightSocial`, `WeightHealth`, `WeightEducation`, `PovertyThreshold`, `WaitLambda`, `WaitMaxDays`, `BaseScoreThreshold`, `PointTablesJson`, `IsActive`, `ReviewOutcome` (nullable `Approved`/`Rejected`), `ReviewComments` (nullable), `ReviewedAt`, `ApprovedAt`, `ActivatedAt`, `CreatedAt`; deactivate instead of delete; one active version at a time |
| `SCORERESULT` | `Id` (`guid`) | `CaseId` → `CASE`, `RuleSetId` → `SCORINGRULESET` | `FinancialScore`, `SocialScore`, `HealthScore`, `EducationScore`, `BaseScore`, `WaitDays`, `WaitFactor`, `PriorityScore`, `PriorityBand`, `CalculatedAt` |
| `SPECIFICNEED` | `Id` (`guid`) | `CaseId` → `CASE`, `ValuedById` → `USER` (`string`), `DeletedById` → `USER` (`string`, nullable) | `Description`, `Category`, `EstimatedPrice`, `FundedAmount`, `Status` (four ERD values), `CreatedAt`, `IsDeleted`, `DeletedAt` (nullable) |
| `DONATIONCATEGORY` | `Id` (`guid`) | — | `Name` (`string`, unique; `Education` or `Health`), `IsActive`; general fund is not a category |
| `DONATION` | `Id` (`guid`) | `DonorId` → `DONOR` (nullable), `CategoryId` → `DONATIONCATEGORY` (nullable) | `GuestReceiptEmail` (nullable; required when `DonorId` is null), `Amount`, `FeeAmount`, `Currency`, `Status` (four ERD values), `CreatedAt`, `ConfirmedAt`; financial record, never physically deleted |
| `PAYMENTTRANSACTION` | `Id` (`guid`) | `DonationId` → `DONATION` | `Gateway`, `GatewayRef` (unique), `Status`, `PayloadHash`, `WebhookReceivedAt`; financial record, never physically deleted |
| `DONATIONALLOCATION` | `Id` (`guid`) | `DonationId` → `DONATION`, `CaseId` → `CASE` (required), `NeedId` → `SPECIFICNEED` (nullable) | `Amount`, `AllocatedAt`; financial record, never physically deleted |
| `LEDGERENTRY` | `Id` (`guid`) | `DonationId` → `DONATION` (nullable), `AllocationId` → `DONATIONALLOCATION` (nullable), `PayoutId` → `PAYOUT` (nullable) | `EntryType` (five ERD values), `Amount`, `CreatedAt`; financial record, never physically deleted |
| `PAYOUT` | `Id` (`guid`) | `CaseId` → `CASE` | `Amount`, `Status` (six ERD values), `Method` (three ERD values), `Reference`, `CreatedAt`, `ExecutedAt`; financial record, never physically deleted |
| `PAYOUTAPPROVAL` | `Id` (`guid`) | `PayoutId` → `PAYOUT`, `ActorId` → `USER` (`string`) | `Step` (three ERD values), `Decision` (two ERD values), `Comment`, `DecidedAt`; immutable historical approval |
| `NOTIFICATIONOUTBOX` | `Id` (`guid`) | `UserId` → `USER` (`string`, required), `DonationId` → `DONATION` (nullable), `PayoutId` → `PAYOUT` (nullable), `CaseId` → `CASE` (nullable), `SpecificNeedId` → `SPECIFICNEED` (nullable) | `Type` (five ERD values), `Channel` (two ERD values), `Subject`, `Body`, `Status` (three ERD values), `Attempts`, `CreatedAt`, `SentAt`, `ReadAt` (nullable; in-app read state), `FailureReason` (nullable, max 1000), `LastAttemptAt` (nullable), `NextAttemptAt` (nullable; retry backoff/lease); preserve delivery status/history |
| `REPORT` | `Id` (`guid`) | `GeneratedById` → `USER` (`string`), `DeletedById` → `USER` (`string`, nullable) | `ReportType`, `PeriodStart`, `PeriodEnd`, `FilePath`, `FileHash`, `CreatedAt`, `IsDeleted`, `DeletedAt` (nullable) |
| `AUDITLOG` | `Id` (`guid`) | `UserId` → `USER` (`string`) | `Action`, `EntityName`, `EntityId`, `OldValue`, `NewValue`, `At`; append-only immutable record |

The approved identity foundation recognizes exactly nine application roles:
`Beneficiary`, `Donor`, `SuperAdmin`, `Manager`, `DocumentReviewer`,
`FieldOfficer`, `PayoutAuditor`, `Treasurer`, and `Auditor`, matching
[`AppRoles.cs`](../../backend/src/SANAD.Domain/Constants/AppRoles.cs).

The approved ERD now links `FAMILY.PrimaryBeneficiaryUserId` directly to the
existing ASP.NET Identity `USER.Id` using a required, unique string foreign
key. Each Beneficiary account owns exactly one family, and each family has
exactly one primary Beneficiary account. The linked Identity user must have the
Beneficiary role. This does not add a duplicate user entity or change the
responsibilities or ownership of `FAMILY` and `FAMILYMEMBER`.
The unique foreign key ensures each Identity user can be linked to at most one
family. A Beneficiary account may remain without a family while it is in
`Pending Onboarding`; normal Beneficiary features are denied until onboarding
completes. The family onboarding operation atomically creates the family and
supplied members, links the family to the existing Identity user, and marks
onboarding complete. The FK and unique index prevent a family from having
multiple primary Beneficiary accounts or a Beneficiary from owning multiple
families.

### Family deactivation reason

The project lead approved adding `FAMILY.DeactivationReason` to the canonical
ERD to satisfy FR-CASE-12 and FR-ROLE-10. It is owned by Module 1, nullable for
active families, and required by the deactivation API when a Manager deactivates
a family. It is a reason field, not a new case status, and it does not grant any
additional data access.

The reason describes the current deactivation only and is cleared on
reactivation. Each deactivation and reactivation must append an immutable audit
record (the Module 5-owned `AUDITLOG` contract) containing the family ID, actor,
event time, action, and the deactivation reason. The audit record is the
historical source; `FAMILY.DeactivationReason` is not history. Module 5 and the
audit integration are not implemented yet, so the current Module 1 code records
the reason but does not yet emit the audit event.

### Case status values

The approved statuses are `Draft`, `PendingReview`, `Verified`, `Rejected`,
`Paused`, `Withdrawn`, and `Closed`. The case workflow in requirements
Section 5.2 is approved:

1. A Beneficiary creates a `Draft` case with a complete survey and submits it
   to `PendingReview`; `SubmittedAt` is set on submission.
2. The Field Officer records the `FieldAssessment` approval while the case is
   `PendingReview`. The Document Reviewer then records the
   `DocumentVerification` decision through the Module 1 case-approval contract.
   Approval moves the case to `Verified`; rejection at either step requires a
   reason and moves it to `Rejected`.
3. A rejected case is returned to `Draft` by its Beneficiary for correction and
   resubmission as the same case. A case may be withdrawn before payout and may
   not be reopened after withdrawal.
4. The Manager records the `Eligibility` decision for a `Verified` case.
   Allocation and payout remain Module 4 responsibilities; the case closes
   after the final payout.
5. Manager family deactivation pauses the family's active case and records the
   transition. Reactivation resumes the most recent prior active status from
   history and accumulates paused days; it must fail rather than guess if that
   prior status is missing.

`CASESTATUSHISTORY` records each status transition. `CASEAPPROVAL` separately
records the actor, ordered step, decision, comment/reason, and decision time.
The one-active-case-per-family rule applies to `Draft`, `PendingReview`,
`Verified`, `Rejected`, and `Paused`; `Closed` and `Withdrawn` are not active.
The case-level transition graph, survey timing, and core role-scoped reads are
approved. Do not add statuses or alter the workflow without approval.

Still unresolved are document-level proof states and replacement/retention,
detailed scoring formulas, how persistence represents both a scoring
recommendation and the Manager's final eligibility decision, allocation/payout
API and event contracts, and reopening conditions beyond the approved
rejected-case correction path.

### Approved Manager family identity-data scope

The project lead explicitly approved Manager read access to the full family
identity profile. For one family, Manager may receive `FAMILY.Id`,
`HeadFullName`, `Address`, `Phone`, `Governorate`, and `CreatedAt`, plus each
`FAMILYMEMBER.Id`, `FamilyId`, `FullName`, `NationalId`, `BirthDate`, `Gender`,
`Relation`, and `IsProvider`. The active-family list remains summarized as
`Id`, `Governorate`, `CreatedAt`, `MemberCount`, and active state.

Manager must not receive `FAMILY.PrimaryBeneficiaryUserId` or
`FAMILYMEMBER.NationalIdHash` in API responses; these are internal identifiers.
This approval does not grant document, raw document-file, financial, or
other-module access. Payout Auditor and Treasurer identity-data access remains
**UNRESOLVED — REQUIRES DECISION** and denied.

Manager identity-data reads and family deactivation/reactivation actions must
append immutable `AUDITLOG` records under FR-ROLE-15. Module 5 owns `AUDITLOG`
and the integration is not implemented yet, so the current Module 1 API exposes
the approved fields without emitting those audit events. That remains pending.

### Approved Document Reviewer identity-verification scope

The project lead approved Document Reviewer read access to the family identity
profile needed to verify National IDs and submitted documents. For one family,
the Document Reviewer may receive the same identity fields as Manager:
`FAMILY.Id`, `HeadFullName`, `Address`, `Phone`, `Governorate`, and `CreatedAt`,
plus each `FAMILYMEMBER.Id`, `FamilyId`, `FullName`, `NationalId`, `BirthDate`,
`Gender`, `Relation`, and `IsProvider`. The active-family list remains
summarized as `Id`, `Governorate`, `CreatedAt`, `MemberCount`, and active state.

The Document Reviewer must not receive `FAMILY.PrimaryBeneficiaryUserId` or
`FAMILYMEMBER.NationalIdHash`. The role must not receive needs assessment,
scoring, priority/ranking, eligibility recommendations, financial records,
allocation, payouts, or unrelated case data. Document metadata and raw document
files are Module 2-owned and must be limited to the specific verification task.

Document Reviewer identity reads must append immutable `AUDITLOG` records under
FR-ROLE-15. Module 5 owns `AUDITLOG` and that integration is not implemented
yet, so the current Module 1 API exposes the approved fields without emitting
the audit event. That remains pending.

## Identity ownership

ASP.NET Core Identity owns authentication users, roles, and user-role
relationships. The current implementation uses `ApplicationUser : IdentityUser`,
`IdentityRole`, and one `AppDbContext`; the existing migration creates the
standard tables. `ApplicationUser.IsOnboardingComplete` records whether a
Beneficiary may use normal Beneficiary features.

The current Identity foundation seeds the eight approved roles, provisions an
initial SuperAdmin from secure configuration, and optionally creates a
development-only Manager account. The Manager seed is not the production
provisioning path. Future registration and authorization work must follow the
requirements document. Do not treat role membership as permission to expose
beneficiary or financial data.

The approved ERD supports the Beneficiary-to-family and guest-donation
workflows. Module 1 implements the `FAMILY`/`FAMILYMEMBER` backend slice and
the `CASE`/`CASESURVEY`/`CASESTATUSHISTORY`/`CASEAPPROVAL` backend workflows.
Module 1's frontend and the other business modules remain unimplemented. The
authentication foundation does not create donation records.

| ERD concept | Existing Identity table |
| --- | --- |
| `USER` | `AspNetUsers` |
| `ROLE` | `AspNetRoles` |
| `USERROLE` | `AspNetUserRoles` |

Do not create duplicate authentication tables or a second authentication system.
`DONOR` remains a business entity and may be linked to the existing Identity user
ID; it is not an alias for `AspNetUsers`. Other modules must reference the
existing Identity user ID when an operation needs an associated user.

### Progressive Beneficiary onboarding

Beneficiary registration creates an Identity account with
`IsOnboardingComplete` false. The account may log in, but server authorization
denies normal Beneficiary features until family onboarding succeeds. Donor and
staff accounts are onboarding-complete by default; Donor registration remains
on the existing public registration flow.

`POST /api/families` is the authenticated Beneficiary onboarding operation. It
requires the family details and at least one family member. It creates the
family and members, links the family through the unique
`FAMILY.PrimaryBeneficiaryUserId`, and sets `IsOnboardingComplete` true in the
same database transaction. A failure must leave both family data and onboarding
state unchanged. The login response exposes the current onboarding state so
the frontend can route incomplete Beneficiaries to onboarding. Backend
authorization checks persisted onboarding state; UI routing is not the security
boundary. Existing Beneficiary accounts are backfilled as complete when a
family link exists and incomplete otherwise.

The ERD declares `USER ||--o| DONOR`: a user has zero or one donor record, and
each donor belongs to exactly one user; `DONOR.UserId` is unique. The ERD also
adds donor attributes not present in the current Identity model. The mapping
differences are recorded below and require an approved persistence decision.

The approved Identity decision is to keep the existing ASP.NET Core Identity
implementation. `USER.Id`, `ROLE.Id`, `USERROLE.UserId`, `USERROLE.RoleId`, and
every foreign key to `USER` are therefore `string`; business entity primary keys
remain `guid`. Do not create duplicate authentication tables or change Identity
to GUID keys.

The remaining conceptual differences from the current implementation are:

- ERD `USER` includes `FullName`, `IsActive`, and `CreatedAt`; the current
  `ApplicationUser` does not define these custom properties.
- ERD `USER.Email` is unique; ASP.NET Core Identity currently enforces unique
  emails through `RequireUniqueEmail`, but the physical Identity schema also
  contains the standard username, claim, login, token, and concurrency columns.
- ERD `ROLE.Name` lists the eight recognized application roles; the current implementation
  seeds those names through `AppRoles`, while Identity also owns role claims.
- The ERD models only `USER`, `ROLE`, and `USERROLE`; the current Identity
  migration additionally contains `AspNetRoleClaims`, `AspNetUserClaims`,
  `AspNetUserLogins`, and `AspNetUserTokens`.

No authentication implementation should be changed in response to the
additional conceptual fields without an approved decision. Identity key
consistency is resolved and must be preserved.

## Shared references and dependencies

The ERD verifies these cross-module references:

- Module 1 owns `CASE`; Modules 2 and 4 reference it through surveys,
  documents, scoring, needs, allocations, and payouts.
- Module 2 owns `SPECIFICNEED`; Module 4 references it through
  `DONATIONALLOCATION.NeedId`.
- Module 3 owns `DONATION`; Module 4 references it through
  `DONATIONALLOCATION.DonationId` and `LEDGERENTRY.DonationId`.
- Module 3 owns `DONOR`; `DONATION` depends on it and the Identity foundation
  owns the linked `USER` when `DONATION.DonorId` is non-null. Guest donations
  have no `DONOR` relationship.
- `FAMILY.PrimaryBeneficiaryUserId` references the existing Identity `USER`
  with a required, unique string foreign key. It is restricted to users with
  the Beneficiary role; each family has exactly one primary Beneficiary, and
  each Beneficiary account owns exactly one family.
- Module 3's `DONATION` is referenced by Module 5's nullable
  `NOTIFICATIONOUTBOX.DonationId`.
- Identity `USER` is referenced by all modules through creator, reviewer,
  uploader, actor, recipient, and generator foreign keys.
- Module 4's `PAYOUT` is referenced by `PAYOUTAPPROVAL` and nullable
  `LEDGERENTRY.PayoutId`; Module 5's `NOTIFICATIONOUTBOX.PayoutId` is also
  nullable and is required for `PayoutImpact` notifications.
- Module 5's `AUDITLOG` has no typed foreign key to the audited entity; it stores
  `EntityName` and `EntityId` as generic values.

The owning developer implements and configures an entity. Other developers use
the agreed entity and application/API contract; they must not create a duplicate
entity or independently change its structure. A cross-module reference does not
automatically require an HTTP/service call: the agreed design is one backend
application with a shared SQL Server database. The owning module still controls
its behavior and contract.

In particular, Module 1 retains ownership of `CASE` and its lifecycle even
though Modules 2 and 4 reference cases and Module 5 may consume case events.
These are consumer dependencies, not shared ownership. The case transition
graph and the three approval steps are approved in requirements Section 5.2.
Module 2 owns `DOCUMENT` and supplies its decision through the
`DocumentVerification` step in Module 1's `CASEAPPROVAL` contract; Module 1
retains case status/history ownership. Module 4 owns allocation and payout and
must coordinate the final-payout signal that closes a case. Module 5 owns
`AUDITLOG` and may consume agreed case events.

When a feature crosses a boundary:

1. Identify the owner and the required reference or contract change before
   editing.
2. Agree on the identifier, nullability, lifecycle, authorization, and response
   shape with the owner.
3. Keep business rules in Domain/Application and expose only the API contract
   needed by the consumer.
4. Include both owners in review for shared contracts, schema changes,
   authorization, sensitive data, or money movement.

### ERD relationship cardinalities

The ERD declares the following relationship cardinalities. In each bullet, the
parent-side count is followed by the child-side count:

- `USER` → `USERROLE`: zero-or-many; `ROLE` → `USERROLE`: zero-or-many.
- `USER` → `DONOR`: zero-or-one; each `DONOR` has exactly one `USER`.
- `USER` → `FAMILY`: zero-or-one family for each Identity user; each `FAMILY`
  has exactly one primary Beneficiary user. The relationship applies only to
  `USER` accounts with the Beneficiary role, and the unique FK prevents one
  Beneficiary account from owning multiple families.
- `USER` → `AUDITLOG`, `NOTIFICATIONOUTBOX`, `REPORT`, `CASE`,
  `CASESTATUSHISTORY`, `CASEAPPROVAL`, `DOCUMENT`, `SCORINGRULESET`,
  `SPECIFICNEED`, and `PAYOUTAPPROVAL`: zero-or-many; each child has exactly
  one referenced user.
- `FAMILY` → `FAMILYMEMBER`: one-or-many; `FAMILYMEMBER` has exactly one
  family. `FAMILY` → `CASE` is zero-or-many; each case has exactly one family.
- `CASE` → `CASESURVEY`: exactly-one-to-exactly-one.
- `CASE` → `DOCUMENT`, `CASESTATUSHISTORY`, `CASEAPPROVAL`, `SCORERESULT`,
  `SPECIFICNEED`, `DONATIONALLOCATION`, and `PAYOUT`: zero-or-many; each child
  has exactly one case.
- `SCORINGRULESET` → `SCORERESULT`: zero-or-many; each result has exactly one
  rule set.
- `DONOR` → `DONATION`: zero-or-many donations per donor; each donation has
  zero-or-one donor (`DonorId` nullable). A non-null `DonorId` references an
  authenticated Donor; null means guest donation.
- `DONATIONCATEGORY` → `DONATION`: zero-or-many donations per category; each
  donation has zero-or-one category (`CategoryId` nullable). Null means the
  general fund; a non-null category is an approved category (`Education` or
  `Health`). Guest donations must have null `CategoryId`.
- `DONATION` → `PAYMENTTRANSACTION` and `DONATIONALLOCATION`: zero-or-many;
  each child has exactly one donation. `DONATIONALLOCATION` → `CASE` is
  required, while its `SPECIFICNEED` reference is zero-or-one per allocation.
- `LEDGERENTRY` has zero-or-one reference to each of `DONATION`,
  `DONATIONALLOCATION`, and `PAYOUT`; the integrity rule below requires exactly
  one of those references.
- `PAYOUT` → `PAYOUTAPPROVAL`: one-or-many; each approval has exactly one
  payout.
- `NOTIFICATIONOUTBOX` has zero-or-one reference to each of `DONATION`,
  `PAYOUT`, `CASE`, and `SPECIFICNEED`; `USER` remains required as recipient.

### Allocation integrity

`DONATIONALLOCATION.CaseId` is required. `NeedId` is nullable so an allocation
may support a case generally or target a specific need. When `NeedId` is
populated, application validation and the database relationship must ensure the
referenced `SPECIFICNEED.CaseId` equals the allocation's `CaseId`. This
same-case rule is not expressible by a simple single-column foreign key.

### Ledger integrity

`LEDGERENTRY.DonationId`, `AllocationId`, and `PayoutId` are all nullable, but
exactly one must be populated. The database must enforce a CHECK constraint
equivalent to:

```sql
(
    CASE WHEN DonationId IS NOT NULL THEN 1 ELSE 0 END
  + CASE WHEN AllocationId IS NOT NULL THEN 1 ELSE 0 END
  + CASE WHEN PayoutId IS NOT NULL THEN 1 ELSE 0 END
) = 1
```

Application validation must also enforce the `EntryType` mapping:

| `EntryType` | Required reference |
| --- | --- |
| `Donation` | `DonationId` |
| `Fee` | `DonationId` |
| `Refund` | `DonationId` |
| `Allocation` | `AllocationId` |
| `Payout` | `PayoutId` |

No amount signs, accounting behavior, or transaction rules are inferred here.

### Donation account and fund constraints

`DONATION.DonorId` is nullable: when populated, it references an authenticated
Donor account; when null, the donation is a guest donation. A guest donation
must carry a `GuestReceiptEmail`, which is null for authenticated donations.
`CategoryId` is nullable and null denotes the general fund; guest donations
must have null `CategoryId`. A non-null category is restricted to the approved
`Education` and `Health` categories. The general fund is not a
`DONATIONCATEGORY`. Enforce the conditional donor/email/category combinations
as a single invariant: guest (`DonorId` null) requires receipt email and null
category; authenticated (`DonorId` non-null) requires null guest receipt email
and may select a category or the general fund. No placeholder Donor account is
created for guests. Donations remain financial records and retain payment
transactions, confirmations, receipts, and ledger tracking regardless of donor
type.

### Notification integrity

`NOTIFICATIONOUTBOX.UserId` is required. The notification `Type` determines
which optional business reference is required:

| `Type` | Required reference |
| --- | --- |
| `DonationImpact` | `DonationId` |
| `PayoutImpact` | `PayoutId` |
| `CaseStatus` | `CaseId` |
| `SpecificNeedCovered` | `SpecificNeedId` |
| `MonthlyReminder` | No business entity reference |

Application validation must enforce these type-specific rules and reject
inconsistent combinations. Each notification must reference exactly the
business entity corresponding to its type, and all unrelated business reference
columns must be null. `MonthlyReminder` must have no business entity reference.
Notification records are preserved with their delivery status/history; retention
and archival policies will be defined separately. No delivery-attempt entity is
introduced by this contract.

Implementation of the approved notification decisions adds read state and retry
fields to the same row instead of new entities: `ReadAt` (in-app read/unread),
`FailureReason` (the meaningful dispatch failure, truncated to the column limit),
`LastAttemptAt`, and `NextAttemptAt` (backoff and worker lease). `IsRead` is a
computed property over `ReadAt`. Inbox queries filter by `UserId` in SQL; the
API never fetches all rows and filters in memory. `IEmailSender` abstracts
delivery with a mock sender only; `Email` is dispatched by the outbox worker and
`SMS` remains an approved channel without a provider.

### Audit log integrity

`AUDITLOG` intentionally keeps the generic `EntityName` and `EntityId` design;
it must not gain one foreign key per business entity. `EntityName` must use
stable, controlled entity-type identifiers. `EntityId` must support both GUID
business identifiers and string Identity identifiers. An index on
`(EntityName, EntityId, At)` is recommended. Audit records are append-only
through normal application operations, and `OldValue`/`NewValue` must not expose
sensitive personal information unnecessarily.

Implementation adds a database append-only trigger on `AUDITLOG`, a single
application facade over the existing audit writer (no second mechanism), and one
reader policy, `AuditLogAccess`, granted to `Manager` and `Auditor` only. Reads
are exposed at `GET /api/admin/audit-logs` with optional `entityName`,
`entityId`, `action`, `take`, and `skip` filters. Sensitive reads record that the
access occurred; identifiers and short outcome tokens only are stored, never
National IDs, passwords, document contents, or free-text personal data.
Audit events may be generated by a user or by the system. `UserId` nullability
remains unresolved until the requirements are reviewed; the ERD is not changed
to resolve that question.

### Soft deletion and historical preservation

The ERD applies ordinary soft deletion selectively using:

- `IsDeleted` (`bool`);
- `DeletedAt` (`datetime`, nullable);
- `DeletedById` (`string`, nullable) referencing Identity `USER`.

Soft deletion fields are applied to `DONOR`, `FAMILY`, `FAMILYMEMBER`, `CASE`,
`DOCUMENT`, `SPECIFICNEED`, and `REPORT`. They are not
applied to financial records, `CASESURVEY`, `CASESTATUSHISTORY`, `CASEAPPROVAL`,
`SCORINGRULESET`, `DONATIONCATEGORY`, `PAYOUTAPPROVAL`, `AUDITLOG`, or Identity
tables. Scoring rules and donation categories use their existing `IsActive`
fields and are deactivated rather than deleted. Identity users use `IsActive`
when historical references exist.

Donations, allocations, payouts, approvals, payment transactions, and ledger
entries must not be physically deleted through normal application operations.
Audit logs and historical status/approval records, including `CASEAPPROVAL`,
remain immutable. Ordinary soft-deleted records remain available to authorized
historical/audit operations.
No cascade physical deletion is introduced across business relationships.
Soft deletion does not authorize retaining personal data indefinitely; applicable
retention and privacy requirements still apply.

For every remaining soft-deletable entity, `IsDeleted = true` requires a
non-null `DeletedAt`, while `IsDeleted = false` requires `DeletedAt = NULL`.
`DeletedById` remains nullable for system-initiated deletion.

## Database and migrations

There is one SQL Server database, one shared `AppDbContext`, and one coordinated
EF Core migration history, and one shared EF Core model snapshot. Developers
own their assigned entities, configurations, application logic, APIs, tests, and
feature-branch migrations when schema changes are required. The project lead
coordinates integration and reviews the shared migration history; this does not
make the project lead responsible for implementing another developer's
Infrastructure code.

Developers may create migrations independently on their feature branches. They
must keep migration and snapshot changes in their branch, apply migrations in
order to their own local SQL Server database, and never blindly overwrite or
accept another developer's model snapshot. They must not delete or modify
another developer's migrations without coordination. If migrations were created
from the same previous snapshot, reconcile them against the latest integrated
model with the project lead. Never merge conflicting migrations merely to make
a pull request pass.

To request a schema change, provide:

- owning module and entity/table;
- business reason and affected use cases;
- columns, types, nullability, keys, indexes, and relationships;
- data migration or backfill needs;
- authorization, privacy, and retention implications;
- compatibility/rollback considerations and tests.

The project lead reviews entity definitions against the approved ERD, EF Core
configurations, relationships, keys, indexes, constraints, migration
operations, snapshot consistency, compatibility with integrated migrations,
data integrity, security, privacy, tests, and Clean Architecture compliance.
The lead may approve, request changes, or ask the developer to reconcile or
regenerate a migration. After approval, the combined migration sequence must be
verified against the integrated solution before it is applied to the shared
development database. This task does not create migrations or modify a
database.

## API and naming conventions

Follow the existing foundation conventions: controllers are the HTTP boundary,
DTOs define API payloads, `ApiResponse<T>` is the standard response envelope
except for `/health`, validation is explicit, and backend authorization is
authoritative. Reuse the existing Axios client and API types on the frontend.
All approved user-facing module workflows must support Arabic text and RTL
layout. Frontend and backend contracts must preserve Unicode/Arabic text in
names, descriptions, comments, reports, notifications, and audit values that
contain approved text. Language selection and English or additional-language
support remain unresolved and must not be invented.

Use the established C# naming conventions for classes and properties. The
Module 1 case statuses, entity keys, and case endpoint contract are defined by
the approved ERD, requirements, and implementation. Exact schemas and endpoint
shapes for unapproved future workflows remain unresolved; do not infer them
from this planning document.

## Standard backend workflow

Every backend feature follows:

1. Analyze requirements, existing code, business rules, ownership, and
   dependencies.
2. Domain: add necessary entities and domain behavior only.
3. Application: add use cases, DTOs, interfaces, and validation.
4. Infrastructure: add EF Core configurations and infrastructure services only
   when needed.
5. API: add endpoints, controllers, and registrations.
6. Testing: add and run focused unit/integration tests.
7. Review: verify architecture, security, consistency, and build results.

Dependency direction is strict: Domain depends on nothing; Application depends
on Domain; Infrastructure depends on Application and Domain; API composes
Application and Infrastructure. Domain and Application never depend on API or
Infrastructure. Do not create classes in every layer automatically.

## Collaboration workflow

1. Receive a task within the assigned module.
2. Create a short-lived `feature/*` branch from the latest `develop`.
3. Read the requirements, ownership, this contract, and applicable instructions.
4. Implement using the established architecture.
5. Test locally and report exact results.
6. Merge the latest `develop` into the feature branch, resolve code/migration/
   snapshot conflicts, and rerun relevant tests.
7. Open a focused pull request against `develop`.
8. Coordinate shared contract and database changes with the owning developer and
   project lead.
9. Merge only after approval, then verify the integrated migration sequence and
   update the local branch/database.

### Pull request checklist

- [ ] Correct module ownership and no duplicate shared entities.
- [ ] Clean Architecture dependency rules are preserved.
- [ ] Relevant tests were added/run and results are reported.
- [ ] Database changes are documented and coordinated; no competing migration.
- [ ] Latest `develop` was merged into the feature branch and conflicts were
  resolved correctly.
- [ ] API contract changes are called out and reviewed.
- [ ] No unrelated files or sensitive data were included.

## Unresolved decisions

- Detailed requirements and acceptance criteria for the remaining module
  workflows are pending; the core Module 1 case lifecycle and role-scoped reads
  are approved in requirements Section 5.2.
- The ERD's conceptual `USER` fields `FullName`, `IsActive`, and `CreatedAt`
  still require a decision about whether and how to extend `ApplicationUser`;
  the existing Identity implementation must remain unchanged until approved.
- Status values and field value lists are recorded from the ERD. For workflows
  not explicitly approved in the requirements, allowed transitions and
  business behavior remain undefined.
- Retention periods and privacy erasure procedures for soft-deleted records,
  documents, notifications, reports, and audit values remain undefined.
- Notification retention and archival policy remains undefined.
- Audit-log retention and archival policy remains undefined; the implemented
  trigger keeps audit rows append-only and indefinitely retained until a policy
  is approved.
- Audit actor nullability for system-generated events remains unresolved pending
  requirements review.
- The exact database implementation of the same-case allocation rule and the
  ledger CHECK constraint must be reviewed when the schema is implemented.
- Cross-module API shapes, document storage behavior, payment gateway behavior,
  and audit/report retention are not defined by the ERD.
- Compatibility with external instruction discovery mechanisms beyond the
  repository's documented Copilot, OpenCode, and Antigravity setup is not
  verified; existing configurations must remain intact.
