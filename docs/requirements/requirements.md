# SANAD (SACMP) — Software Requirements Specification

## Document status and source basis

This specification consolidates the detailed SANAD requirements supplied with
the project and the decisions recorded in the repository. It defines the
intended V1 behavior; it is **not** an implementation-status report. The
authentication foundation and `/api/me` reference feature exist, but this
document does not mark any business requirement complete merely because the
foundation exists.

The original specification's requirement identifiers are retained where
available. Its two supplied text versions differed on several scoring formulas;
those differences were resolved and the approved formulas are recorded in
Section 5.4 and implemented in `SANAD.Domain.Scoring`.
The canonical entity model is
[`../architecture/sanad_erd.mermaid`](../architecture/sanad_erd.mermaid).
The older ERD embedded in the supplied text is not copied here because it
conflicts with the approved project ERD and Identity decisions.

The labels in this document mean:

- **Confirmed project decision**: an architectural, ownership, or scope
  decision recorded by the project.
- **Requirement from original specification**: intended V1 behavior retained
  from the supplied requirements.
- **UNRESOLVED — REQUIRES DECISION**: conflicting or missing business behavior
  that must be decided before it is implemented.
- **Implementation note**: a cross-reference to the project architecture; it
  does not add a business requirement.

## 1. Introduction and purpose

SANAD (Smart Aid & Charity Management Platform, SACMP) supports charitable
donations and aid distribution. It is intended to help staff register family
needs, verify supporting evidence, assess need consistently, allocate
donations, authorize and execute assistance, communicate confirmed outcomes,
and report on activity while protecting beneficiary identities.

This document is for the project team, developers, testers, instructors, and
charity stakeholders. It records confirmed requirements, decisions, and
unresolved questions so that implementation does not silently invent business
rules.

The original specification identifies three problems the system is intended to
address: duplicate aid across charities, subjective manual need decisions, and
fraud risks from unverified documents.

## 2. Scope, system overview, and constraints

### 2.1 V1 scope

The original specification identifies the following as core V1 capabilities:

- Family registration, identity validation, case management, and lifecycle.
- Document collection and verification.
- Needs assessment, scoring, and a waiting-time priority factor.
- Specific-need valuation and funding.
- Monetary donations and payment-gateway integration.
- Fund allocation and a three-step payout approval and execution workflow.
- Email and SMS notifications after confirmed events.
- PDF receipts and operational, financial, and audit reports.
- Background processing for notifications, reports, payment expiry, scoring,
  allocation, and reminders.

The confirmed project decision is that **core business functionality,
including payment integration, email, and SMS, is required for V1**. The
selection of providers and unresolved business rules remain open; provider
uncertainty does not make these capabilities optional.

### 2.2 Out of scope

- Stock matching, inventory tracking, and donation of physical goods. The
  charity purchases items using allocated funds.
- Donor browsing, searching, or selecting beneficiary cases.
- A microservices architecture or separate databases for the modules.
- Assuming a particular hosting provider.

### 2.3 Confirmed technology and architecture decisions

- Backend: .NET 10 LTS and ASP.NET Core Web API, using Clean Architecture.
- Frontend: React, TypeScript, and Vite.
- Persistence: SQL Server with EF Core.
- Authentication: ASP.NET Core Identity and JWT.
- Deployment unit: one application organized into modules; not microservices.
- Repository: one monorepo containing the backend and frontend applications.
- The backend uses one shared SQL Server database, one `AppDbContext`, one
  coordinated EF Core migration history, and one shared model snapshot.
- Hosting-provider availability is not a project constraint.

**Implementation note:** the architectural dependency rules and development
workflow are defined in [`../../backend/AGENTS.md`](../../backend/AGENTS.md)
and [`../architecture/foundation.md`](../architecture/foundation.md). This
requirements document defines expected behavior and does not replace those
implementation instructions.

### 2.4 Team and module ownership

Five full-stack developers each own the backend and frontend implementation,
tests, and integration for their assigned module. Ownership is unchanged from
[`../team/README.md`](../team/README.md) and the individual assignment files.
The modules share one application and database; ownership does not imply
separate services or databases.

| Developer | Module | Owned business entities |
| --- | --- | --- |
| 1 | Identity & Case Management | `FAMILY`, `FAMILYMEMBER`, `CASE`, `CASESURVEY`, `CASESTATUSHISTORY` |
| 2 | Document Verification & Assessment | `DOCUMENT`, `SCORINGRULESET`, `SCORERESULT`, `SPECIFICNEED` |
| 3 | Donations & Payments | `DONOR`, `DONATIONCATEGORY`, `DONATION`, `PAYMENTTRANSACTION` |
| 4 | Fund Allocation & Payouts | `DONATIONALLOCATION`, `LEDGERENTRY`, `PAYOUT`, `PAYOUTAPPROVAL` |
| 5 | Notifications, Reporting & Audit | `NOTIFICATIONOUTBOX`, `REPORT`, `AUDITLOG` |

ASP.NET Core Identity remains the shared owner of authentication users, roles,
and user-role relationships. No module may create duplicate business versions
of `USER`, `ROLE`, or `USERROLE`. Cross-module references must use the agreed
contracts and identifiers in
[`../integration/module-contracts.md`](../integration/module-contracts.md).

### 2.5 Language and text

- **Confirmed project decision:** Arabic must be supported. Arabic text must
  render correctly in right-to-left layouts and remain intact through the
  frontend, APIs, database, notifications, and reports.
- Names, addresses, comments, report content, and other approved user text must
  preserve Arabic/Unicode data without corruption.
- The original specification asks for Arabic and English UI and bilingual
  notification templates. Earlier project decisions say English and additional
  language support are not approved.

**UNRESOLVED — REQUIRES DECISION:** confirm whether English support from the
original specification remains in V1. Arabic is required regardless. Do not
silently remove the original English requirement or treat it as approved while
this conflict remains.

### 2.6 Regulatory and delivery constraints

- The original specification targets alignment with Egypt's Personal Data
  Protection Law (Law 151/2020). The project must obtain appropriate legal
  review; this document is not a legal compliance assessment.
- The delivery team has five developers and approximately ten days.
- No hosting-provider availability assumption is imposed. The original uptime
  target remains listed under non-functional requirements and needs feasibility
  confirmation.

## 3. Definitions and terminology

| Term | Meaning |
| --- | --- |
| Case | A family's aid request, identified in operational workflows by an anonymous Case ID. |
| Main Admin | The SuperAdmin role for staff administration. This role has no automatic access to beneficiary identity or business data. |
| Eligibility | Whether a family qualifies for assistance; distinct from priority, allocation, and payout. |
| Priority score | The case score after applying the approved waiting-time factor; it orders eligible cases and does not determine eligibility. |
| RBAC | Role-based access control. |
| IPC | Income per capita after rent; its exact formula is unresolved in Section 5.4. |
| Payout | A proposed or confirmed release of funds for a case, subject to the approval workflow. |
| Proof | A document or other evidence submitted in support of a case. |
| Identity user ID | The string key owned by ASP.NET Core Identity. |
| Business entity ID | A GUID key for a business entity, as specified by the approved ERD. |

## 4. User roles, permissions, and privacy

SANAD distinguishes public account types, staff roles, and guest donation:

| Account type / role | Creation and assignment | Approved responsibility and boundary |
| --- | --- | --- |
| Super Admin | Staff account created and assigned through the administrative process; initial account provisioned by secure, idempotent seeding | Manages staff accounts, staff roles and access, and system-level administration. This role does not automatically grant access to beneficiary cases, identity documents, donations, allocations, or payouts, or authorize charity operations. |
| Manager | Staff account created and assigned by Super Admin | Reviews system eligibility recommendations and makes the final eligibility decision; may override the recommendation only with a reason while preserving both recommendation and decision. The only role that may deactivate/reactivate a family account; deactivation requires a reason. Participates in the approved payout authorization step. |
| Document Reviewer / Validator | Staff account created and assigned by Super Admin | Verifies National IDs and submitted documents; handles correction requests and verification outcomes; records whether each specific need is suitable for partial assistance and why, or requires full assistance and why partial assistance is unsuitable. May read the family identity profile required for verification under Section 4.3, but must not receive needs assessment, scoring/ranking/priority, eligibility recommendations, financial, allocation, or payout data. Does not decide final family eligibility, authorize allocation, or execute payouts. |
| Field Officer | Staff account created and assigned by Super Admin | Performs family valuation and needs assessment using a case reference and only the non-identifying assessment information needed, including household size, income, expenses, housing conditions, and medical and education needs. Must not access names, contact information, National IDs, identity documents, or unnecessary identifying information; must not perform identity verification or family registration. |
| Auditor | Staff account created and assigned by Super Admin | Independently reviews proposed scoring rule sets (weights, point tables, eligibility thresholds, priority parameters) and records the review outcome with comments; an Approved review automatically activates that version; may view audit logs. Must not create or edit scoring rule sets, and does not receive Manager permissions. Distinct from Payout Auditor: holds no payout authorization, approval, or execution permission. Does not receive identity-data access. |
| Payout Auditor | Staff account created and assigned by Super Admin | Performs only the assigned payout auditing responsibilities in the approved payout workflow. Do not infer access to identity information or unrelated modules. |
| Treasurer | Staff account created and assigned by Super Admin | Executes payouts only after required Manager authorization and Payout Auditor approval. Must not independently approve their own payout or gain unrelated module access. |
| Donor | Public registration path; system assigns the Donor role | Authenticated donations; may view only their own donation history, payment status, receipts, category, and anonymized impact updates. May donate to the general fund or an approved category, never select a family, browse cases, or see beneficiary identity/private case information. |
| Beneficiary | Public registration path; system assigns the Beneficiary role | Registers their family and submits applications; may track only their own family's cases, statuses, corrections, decisions, and relevant notifications. May remove documents from their own case only while it is in `Draft`; document changes are locked during review. May request information updates for authorized staff review and withdraw a submitted case before payout subject to safeguards. Cannot view other families or priority scores, change account type, or reopen a withdrawn case. |
| Guest donor | No account or role | May donate to the general fund only, providing amount, payment details, and an email for receipt. Guest donations are not associated with a Donor account or donation category. Financial records and payment confirmations are retained. |

Donor and Beneficiary are mutually exclusive account roles. Public registration
offers only the Donor and Beneficiary paths and the system assigns the matching
role; it never offers staff roles. Users cannot change account type themselves.
They must contact administration and follow an authorized administrative
process. Beneficiary registration is not an eligibility decision or approval
for assistance.

The table defines responsibilities, not blanket access to all data needed to
perform them. Apply least privilege and server-side authorization. Grant only
the minimum data explicitly approved for a task; do not infer permissions from
role names, entity ownership, UI visibility, or the ERD. Manager family
identity-data access is explicitly approved in Section 4.2, and Document
Reviewer identity-verification access is approved in Section 4.3. Beneficiary
identity-data access for Payout Auditor and Treasurer remains
**UNRESOLVED — REQUIRES DECISION**. Any access beyond the approved sections, the
Document Reviewer’s approved verification scope, or the Field Officer’s
explicitly non-identifying assessment view is not authorized by this
requirements document.

### 4.1 Authorization and privacy requirements

- **FR-ROLE-1:** The system shall distinguish the approved public account
  types, staff roles, and guest-donor flow above. Donor and Beneficiary are
  mutually exclusive account roles; a guest donor has no account role.
- **FR-ROLE-2:** Each protected API operation shall enforce the required role
  or policy on the server. Unauthorized access shall not be granted; requests
  from authenticated users without permission shall return HTTP 403.
- **FR-ROLE-3:** Public registration shall assign only the selected public
  account type. Staff roles can be assigned or changed only by Super Admin
  through the administrative process. Users cannot change their own account
  type or role.
- **FR-ROLE-4:** Super Admin access is limited to staff/system administration
  unless a separate business-data permission is explicitly approved. Staff
  administration does not imply access to beneficiary or financial records.
- **FR-ROLE-5:** Field Officer assessment views shall use a case reference and
  only necessary non-identifying information; they shall exclude names,
  contact information, National IDs, identity documents, and unnecessary
  identifying information.
- **FR-ROLE-6:** Donors and guest donors shall not browse, search, select, or
  receive information about individual beneficiary cases. Donors may see only
  their own donation information and anonymized impact updates.
- **FR-ROLE-7:** Beneficiaries shall access only their own family's data and
  shall never receive another family's information or priority score.
- **FR-ROLE-8:** Document Reviewer access shall be limited to the family identity
  profile approved in Section 4.3 and to National ID and submitted-document
  information strictly necessary for verification, related correction handling,
  and verification outcomes. This role shall not receive needs assessment,
  scoring/ranking/priority, eligibility recommendations, financial, allocation,
  or payout data, and shall not decide final eligibility or authorize
  allocation/payout.
- **FR-ROLE-9:** Manager shall make final eligibility decisions and may
  override system recommendations only with a recorded reason. Preserve the
  original recommendation and final decision. Manager must not silently
  modify calculated priority scores.
- **FR-ROLE-10:** Only Manager may deactivate or reactivate a family account.
  Deactivation requires a recorded reason.
- **FR-ROLE-11:** Payout authorization, audit, and execution are separate
  steps. A user may not perform multiple approval steps for the same payout;
  Treasurer cannot approve their own payout and can execute only after Manager
  authorization and Payout Auditor approval.
- **FR-ROLE-12:** Staff account creation, staff-role assignment/change, and
  staff activation/deactivation belong to Super Admin. Record these security-
  sensitive changes in the audit trail.
- **FR-ROLE-13:** Guest donations must not create or imply a Donor account and
  must not be assigned a donation category.
- **FR-ROLE-14:** Each role receives only data explicitly needed for its
  approved responsibility. Backend APIs, reports, exports, logs, and
  notifications enforce the same privacy boundary; frontend route guards are
  not authorization.
- **FR-ROLE-15:** Role-assignment changes shall be audit-logged and take effect
  on the next token refresh, subject to the approved token lifecycle. Any
  explicitly approved access to beneficiary identity data, including Manager
  family-profile reads under Section 4.2 and Document Reviewer verification
  reads under Section 4.3, shall also be audit-logged.

**UNRESOLVED — REQUIRES DECISION:** define whether Payout Auditor or Treasurer
may access any beneficiary identity information, and the exact minimum case,
document, scoring, financial, and report fields Manager, Payout Auditor, and
Treasurer may view. Manager family identity access is limited to the approved
scope in Section 4.2, and Document Reviewer identity access is limited to
Section 4.3. The exact document-verification fields Document Reviewer may view
remain **UNRESOLVED — REQUIRES DECISION** and belong to Module 2. Do not grant
access beyond those scopes based on prior matrices, the ERD, or assumptions
about workflow. The exact read/update/export/delete permissions not defined
above also require approval. Beneficiary case-document removal is limited to
the user's own `Draft` case as specified in FR-DOC-11.

### 4.2 Approved Manager family identity-data scope

The project lead explicitly approved Manager read access to the full family
identity profile so Manager can make final eligibility decisions and manage
family accounts. This is the only approved beneficiary identity-data access for
Manager; it does not grant access to documents, raw document files, financial
records, or another module's data.

For an individual family profile, Manager may receive:

| Entity | Approved fields |
| --- | --- |
| `FAMILY` | `Id`, `HeadFullName`, `Address`, `Phone`, `Governorate`, `CreatedAt` |
| `FAMILYMEMBER` | `Id`, `FamilyId`, `FullName`, `NationalId`, `BirthDate`, `Gender`, `Relation`, `IsProvider` |

For the active-family list, Manager may receive only `Id`, `Governorate`,
`CreatedAt`, `MemberCount`, and active state.

Manager must not receive these internal identifiers in any API response:

- `FAMILY.PrimaryBeneficiaryUserId`
- `FAMILYMEMBER.NationalIdHash`

Manager identity-data reads and family deactivation/reactivation actions shall
be audit-logged under FR-ROLE-15. The Module 5 `AUDITLOG` integration is not
implemented yet; until it exists, this approved scope is not fully compliant
with the audit requirement and must be recorded as pending integration.

The exact case, document, scoring and financial fields visible to Manager
beyond Section 4.2 remain **UNRESOLVED — REQUIRES DECISION**. The Manager
dashboard metrics are defined in Section 5.10.

### 4.3 Approved Document Reviewer identity-verification scope

The project lead approved Document Reviewer read access to the family identity
profile needed to verify National IDs and submitted documents. This scope exists
only for verification and correction handling. It does not grant access to needs
assessment, scoring, priority/ranking, eligibility recommendations, financial
records, allocation, payouts, or unrelated case data.

For an individual family under verification, the Document Reviewer may receive:

| Entity | Approved fields |
| --- | --- |
| `FAMILY` | `Id`, `HeadFullName`, `Address`, `Phone`, `Governorate`, `CreatedAt` |
| `FAMILYMEMBER` | `Id`, `FamilyId`, `FullName`, `NationalId`, `BirthDate`, `Gender`, `Relation`, `IsProvider` |

For the active-family list, the Document Reviewer may receive only `Id`,
`Governorate`, `CreatedAt`, `MemberCount`, and active state.

The Document Reviewer must not receive these internal identifiers in any API
response:

- `FAMILY.PrimaryBeneficiaryUserId`
- `FAMILYMEMBER.NationalIdHash`

The Document Reviewer must not receive `SPECIFICNEED` data, scoring results,
priority or ranking values, eligibility recommendations, financial records, or
unrelated case data. Document metadata and raw document files are Module 2's
scope and must be limited to the specific verification task.

For queue coordination only, the Document Reviewer may receive a boolean
`FieldAssessmentApproved` flag for the current submission cycle. It indicates
whether the case is ready for document-verification approval; it must not expose
field-assessment answers, comments, or the Field Officer's identity.

Document Reviewer identity-data reads shall be audit-logged under FR-ROLE-15.
The Module 5 `AUDITLOG` integration is not implemented yet; until it exists,
this approved scope is not fully compliant with the audit requirement and must
be recorded as pending integration.

## 5. Functional requirements

Requirements below preserve the supplied specification's detailed content
unless an explicit approved project decision supersedes it or an item is marked
unresolved. Their presence does not indicate that they have been implemented.

### 5.1 Authentication, accounts, and National ID

#### Authentication, registration, and accounts

- **FR-AUTH-1:** The system shall authenticate users through ASP.NET Core
  Identity and issue short-lived JWT access tokens with refresh-token rotation.
  The original target access-token lifetime is 15 minutes.
- **FR-AUTH-2:** Passwords shall be stored using secure password hashing.
  Accounts shall be locked after five failed login attempts.
- **FR-AUTH-3:** Public registration shall offer exactly two paths: Donor or
  Beneficiary. The system assigns the corresponding mutually exclusive public
  role. Public registration must never offer or assign staff roles.
- **FR-AUTH-4:** Beneficiary registration creates an Identity account in
  `Pending Onboarding`. The Beneficiary may authenticate to complete family
  onboarding, but normal Beneficiary features remain unavailable until the
  family is created and linked successfully. Completing onboarding creates the
  family and its supplied members, links the family to the existing Identity
  user, and marks onboarding complete in one database transaction. This does
  not make the family eligible or approved for assistance.
- **FR-AUTH-5:** Donor email verification is deferred from the MVP to a later
  phase. During the MVP, Donors may register, sign in, and refresh tokens while
  `EmailConfirmed` is false. An unverified email shall not be treated as proof
  of account ownership or used for account recovery. Phone verification by OTP
  remains optional in the original specification.
- **FR-AUTH-6:** Except for the initial Super Admin provisioned as described
  in FR-AUTH-8, staff accounts shall be created through the administrative
  process. Only Super Admin may create staff accounts, assign or change staff
  roles, and activate or deactivate staff accounts. In the MVP, each
  staff account shall have exactly one role from `Manager`,
  `DocumentReviewer`, `FieldOfficer`, `PayoutAuditor`, `Treasurer`, or
  `Auditor`.
  Staff-administration APIs shall not assign `SuperAdmin` or convert a public
  Donor or Beneficiary account into a staff account. Super Admin supplies the
  initial staff password for secure communication outside the application;
  an invitation-email workflow is deferred. A forced password change is not
  required in this MVP. Deactivated staff accounts cannot log in or refresh
  tokens; access tokens issued before deactivation remain valid until expiry.
- **FR-AUTH-7:** Users cannot change their account type themselves. A requested
  change requires contact with administration and an authorized administrative
  process.
- **FR-AUTH-8:** The initial Super Admin shall be provisioned by secure,
  idempotent seeding. Credentials must come from configuration or secure
  secrets and must never be committed to Git or stored as plaintext passwords.
- **FR-AUTH-9:** Authentication, login, and OTP endpoints shall be protected
  against repeated attempts as specified by NFR-1.

Donor email verification is deferred from the MVP by project-lead decision.
Unconfirmed Donor accounts may sign in during this phase; the email remains
unverified. Email delivery is still required for approved receipts and
notifications, and its provider remains unselected.

Staff-administration API mutations are currently available only in the
Development environment while durable audit integration is pending. They must
remain unavailable outside Development and must not be released until the
Module 5 audit writer records the FR-ROLE-12 events.

ASP.NET Core Identity is the source of truth for users, roles, and
authentication. These requirements do not authorize a second authentication
system or duplicate `USER`, `ROLE`, or `USERROLE` tables.

#### Egyptian National ID

- **FR-ID-1:** The system shall validate that an Egyptian National ID contains
  exactly 14 digits and validate its format.
- **FR-ID-2:** Validation shall extract the century, birth date, governorate
  code, and gender from the encoded information according to the officially
  applicable Egyptian National ID structure, where applicable. The original
  specification states odd gender digit = male and even gender digit = female.
- **FR-ID-3:** The system shall calculate age from the extracted birth date.
- **FR-ID-4:** A National ID shall be unique across all families. A person
  shall not be registered in two families, including in different household
  roles. A duplicate shall be rejected. Identity verification shall be
  performed by the Document Reviewer.

**Resolved structural rules (implemented):** the ID is exactly 14 digits, its
first digit must be `2` (1900-1999) or `3` (2000-2099), digits 2-7 must form a
real calendar date, that date cannot be in the future, and an age above 120 is
rejected. The governorate code is extracted from digits 8-9 and the gender digit
is the 13th digit (odd = male, even = female). Age is calculated from the
encoded birth date. The parser is
`Application/Common/EgyptianNationalId.cs`.

**UNRESOLVED — REQUIRES DECISION:** the approved governorate-code list, the
check-digit algorithm, and canonicalization before the HMAC calculation. The
parser extracts the governorate code but does not validate it against a list.

### 5.2 Family registration and case management

- **FR-CASE-1:** A Beneficiary shall be able to register their own family and
  members, subject to National ID validation and privacy requirements.
  Authorized staff may perform only the family/case operations explicitly
  assigned to their role; Field Officers must not perform family registration.
- **FR-CASE-1a:** A Beneficiary Identity account may initially exist without a
  family while its onboarding state is `Pending Onboarding`; during this state,
  it may access only authentication, the current-user endpoint, and the family
  onboarding operation. Normal Beneficiary features shall be denied until
  onboarding is complete. Completing onboarding shall atomically create the
  family and supplied family members, link the family to the existing ASP.NET
  Core Identity user ID, and mark onboarding complete. Each completed
  Beneficiary account owns exactly one family, and each family has exactly one
  primary Beneficiary account. Do not create a duplicate Identity user entity.
  This ownership link does not change the responsibilities of `FAMILY` or
  `FAMILYMEMBER`.
- **FR-CASE-2:** A case shall be associated with its family through an
  internal identifier and shall use an anonymous Case ID in operational
  workflows.
- **FR-CASE-3:** The system shall support the approved case states `Draft`,
  `PendingReview`, `Verified`, `Rejected`, `Paused`, `Withdrawn`, and `Closed`.
  The approved workflow is `Draft -> PendingReview` on Beneficiary submission
  with a complete survey; `FieldAssessment` approval by the Field Officer,
  followed by `DocumentVerification` approval by the Document Reviewer while
  `PendingReview`; `Verified` after document-verification approval; scoring;
  `Eligibility` approval by the Manager; allocation/payout; then automatic
  `Closed` after the final payout. Rejection at any approval step requires a
  reason and moves the case to `Rejected`; the Beneficiary returns the same case
  to `Draft` for correction and resubmission. `Paused` represents the
  family-deactivation pause in FR-CASE-11 and `Withdrawn` represents beneficiary
  withdrawal under FR-CASE-9.
- **FR-CASE-4:** A case submission and each change of case state shall record
  the relevant actor, time, previous state, next state, and reason where
  required. Case status history shall be immutable. Each approval decision
  shall also be appended to the Module 1-owned, append-only `CASEAPPROVAL`
  record with actor, step, decision, comment/reason, and decision time;
  `CASEAPPROVAL` does not replace `CASESTATUSHISTORY`.
- **FR-CASE-5:** A case shall not be scored for publication or receive aid
  until it is `Verified`.
- **FR-CASE-6:** A case survey shall capture the assessment inputs listed in
  the approved ERD, including monthly income and rent, family size, housing
  type, provider status, children under six, chronic illness count, disability
  severity, medical expenditure, school-age children, children in school, and
  home condition. A complete survey is required at submission; `SubmittedAt` is
  set only then. The Beneficiary may edit the survey in `Draft`; a Field Officer
  may edit it while `PendingReview` until `FieldAssessment` is approved, using
  only non-identifying assessment information.
- **FR-CASE-7:** A family may submit multiple cases over time, but only one case
  at a time may be in an active state: `Draft`, `PendingReview`, `Verified`,
  `Rejected`, or `Paused`. The system shall block another submission while one
  exists and explain why. `Closed` and `Withdrawn` are not active; after a case
  is `Closed`, the family may submit another case. A `Rejected` case is corrected
  and resubmitted as the same case rather than replaced by a new case.
- **FR-CASE-8:** Each case has its own assessment, needs, status, and priority
  calculation. Previous cases remain available for authorized historical
  reference.
- **FR-CASE-9:** A family may withdraw a submitted case at any stage before
  payout. Withdrawal requires deliberate confirmation and a clear explanation
  of consequences; the withdrawal reason is optional. Retain the withdrawn
  case for history and audit, do not delete it, and do not allow it to be
  reopened. The family must submit a new case when eligible.
- **FR-CASE-10:** If funds were allocated before withdrawal, follow the
  approved allocation-reversal workflow. Never silently release or reuse
  allocated funds.
- **FR-CASE-11:** Deactivating a family account pauses its active case to
  `Paused` and appends a `CASESTATUSHISTORY` record with the deactivation reason.
  Reactivation selects the most recent `CASESTATUSHISTORY` record with
  `ToStatus = Paused`, accumulates paused days, and resumes the case to that
  record's `FromStatus`. Preserve the original `SubmittedAt` and complete history,
  including deactivation and reactivation events in the immutable audit record
  required by FR-CASE-12. If the prior status is missing from history, resume
  fails rather than guessing.
- **FR-CASE-12:** Only Manager may deactivate or reactivate a family account.
  Deactivation requires a mandatory reason. Notify the family of deactivation
  or reactivation and include the reason where applicable. The recorded reason
  describes the current deactivation and is cleared on reactivation. Each
  deactivation and reactivation shall be appended to the immutable audit/history
  record with the family ID, actor, event time, action, and the deactivation
  reason; the current reason field is not the historical record.
- **FR-CASE-13:** A family account remains active after all its cases are
  closed. A family may request account deletion only when it has no active
  cases or financial records. Account deletion must not delete legally
  required financial, allocation, payout, or audit records.
- **FR-CASE-14:** Beneficiaries may request updates to submitted family
  information; the changes do not take effect until authorized staff review.
- **FR-CASE-15:** Before final submission, the Beneficiary shall confirm the
  action after being told that the survey and documents cannot be changed while
  the case is under review. Backend state validation remains authoritative.

**Approved case lifecycle:** the transition graph, transition authorization,
rejection correction/resubmission path, and survey timing in FR-CASE-3–7 are
approved. `CASE.CreatedByUserId` is required; `CASE.SubmittedAt` is nullable
until the Beneficiary submits a complete survey. Case reads are role-scoped:
the owning Beneficiary sees own cases with survey, approvals, and status
history; Manager sees the approved case queue projection; Document Reviewer sees
only `PendingReview`/`Verified` verification cases without survey; Field Officer
sees only `PendingReview` non-identifying case data.

**UNRESOLVED — REQUIRES DECISION:** exact document-level proof lifecycle and
replacement/retention, detailed scoring formula decisions, allocation/payout API
and event contracts, reopening conditions beyond same-case rejection
resubmission, and exact case/document/scoring/financial fields not described
above remain undefined and denied. The persistence shape for preserving both an
eligibility recommendation and the Manager's final decision still requires an
approved implementation contract; the decision history itself is required.

Module 1 owns `CASE`, `CASESTATUSHISTORY`, and append-only `CASEAPPROVAL` and
records all case transitions and approval decisions. Module 2 owns `DOCUMENT`
and records the Document Reviewer's `DocumentVerification` step through the
Module 1 case contract; it does not own case status. Document evidence fields,
proof-level status, and document replacement/retention remain Module 2 decisions
and are **UNRESOLVED — REQUIRES DECISION**; do not infer access to needs,
scoring, financial, or unrelated case data.

### 5.3 Document verification

- **FR-DOC-1:** Authorized applicants or staff shall be able to submit
  supporting proofs for a case: National ID, birth certificates, income
  proof, medical reports, and rent or housing proof.
- **FR-DOC-2:** The original proof workflow shall support `Draft`,
  `Pending Review`, `Verified`, and `Rejected` states.
- **FR-DOC-3:** Only the Document Reviewer shall verify or reject proofs.
  Rejection shall require a reason. The case-level `DocumentVerification` step
  is an ordered Module 1 approval step recorded in `CASEAPPROVAL`; approval
  moves the case to `Verified`, rejection moves it to `Rejected`, and neither is
  the final family eligibility decision. Document-level proof lifecycle fields
  remain Module 2-owned.
- **FR-DOC-4:** The reviewer queue shall identify cases by anonymous Case ID
  and display only evidence needed for review. It shall not display the
  identity profile, contact details, address, or full family composition.
- **FR-DOC-5:** Every state change shall record who changed it, when, the
  previous and new state, and the reason where applicable.
- **FR-DOC-6:** A case shall not be scored for publication or receive aid
  until its required verification is complete.
- **FR-DOC-7:** Uploaded files shall be PDF, JPG, or PNG and no larger than
  5 MB each. Files shall be stored outside the web root.
- **FR-DOC-8:** Document review shall be evidence-only. Names printed on a
  proof are part of the evidence and shall not be searchable, copied into
  system identity fields, or included in exports through reviewer workflows.
- **FR-DOC-9:** Every authorized document view shall be logged. The displayed
  document shall carry a watermark identifying the viewer by
  username.
- **FR-DOC-10:** For each specific need, the Document Reviewer / Validator
  shall explicitly record whether partial assistance is suitable and why, or
  whether full assistance is required and why partial assistance is
  unsuitable. The system shall not automatically split every need.
- **FR-DOC-11:** A Beneficiary may remove any document from their own case only
  while the case is in `Draft`. Document uploads and removals are blocked while
  the case is under review; they become available again only if the case is
  returned to `Draft` for correction. Removal is a soft delete: the document is
  hidden from the active case list, while its file and internal record are
  retained. Retention and erasure periods remain unresolved.

**UNRESOLVED — REQUIRES DECISION:** the source does not define document
replacement, resubmission, retention, permitted file counts, malware scanning,
or proof-level verification status. The case-level workflow is approved by
FR-CASE-3 and FR-DOC-3; do not assume it defines each document's lifecycle.

### 5.4 Needs assessment and scoring

The scoring engine shall produce a need score from 0 to 100, with higher scores
representing greater need. It shall calculate component scores `F` (Financial),
`S` (Social), `H` (Health), and `E` (Education & Living), then apply a
waiting-time factor to produce `PriorityScore`. Keep eligibility, priority,
allocation, and payout separate: the system produces an eligibility
recommendation and calculates priority; Manager makes the final eligibility
decision; priority orders eligible cases for allocation and is not an approval
or a financial transaction.

#### Master base score

The supplied specification gives:

`BaseScore = wF * F + wS * S + wH * H + wE * E`

with source defaults `wF = 0.35`, `wS = 0.25`, `wH = 0.25`, and `wE = 0.15`.
Weights are configurable, must each be within `[0, 1]`, and must sum to `1.00`.

#### Financial score (F; source default weight 35%)

- `F_income = 100 * max(0, 1 - IPC / T)`, where `T` is the configurable
  poverty threshold per person. The score shall be zero when `IPC >= T`.
- `F_housing`: owned = 0, rented = 60, no stable housing = 100.
- `F = 0.80 * F_income + 0.20 * F_housing`.

**Resolved decision (implemented):** the approved expression is
`IPC = max(0, (MonthlyIncome - MonthlyRent) / FamilySize)`.
Family size must be at least 1, and negative income after rent is treated as
zero. The income score is zero when `IPC >= T`. The implementation is
`Domain/Scoring/FinancialScoreCalculator.cs`.

#### Social score (S; source default weight 25%)

- Provider status `P` (maximum 50): widow = 50, orphan household = 50,
  disabled provider = 45, unemployed = 40, daily worker = 35, other = 0.
- Family-size factor `Z` (maximum 25): five points for each family member
  above two, capped at 25.
- Children-under-six factor `C` (maximum 25): eight points per child, capped
  at 25.
- `S = min(100, P + Z + C)`.

#### Health score (H; source default weight 25%)

- Chronic illness factor `I`: 25 points per case, capped at 40 total.
- Disability factor `D`: none = 0, mild = 15, moderate = 25, severe = 35.
- `H = min(100, I + D + M)`.

**Resolved decision (implemented):** `M = 25 * min(1, MonthlyMedicalSpend / MonthlyIncome)`.
When income is zero, `M` is 25 if medical spend is greater than zero,
otherwise 0. The implementation is `Domain/Scoring/HealthScoreCalculator.cs`.

#### Education and living score (E; source default weight 15%)

- Home condition: poor = 100, fair = 50, good = 0.
- `E = 0.50 * Edu + 0.50 * Home`.
- The source says `Edu = 0` when there are no school-age children.

**Resolved decision (implemented):** `Edu = 100 * (1 - ChildrenInSchool / SchoolAgeChildren)`,
and `Edu = 0` when there are no school-age children. More children in school
than school-age children is invalid input and is rejected. The implementation
is `Domain/Scoring/EducationScoreCalculator.cs`.

#### Waiting-time factor, priority score, and rule versions

- `D` is the number of days since successful application submission. Waiting
  time continues during verification, assessment, and waiting for funds.
  Rejection/correction handling does not silently pause or reset this clock.
- `W = 1 + lambda * (min(D, D_max) / D_max)`.
- Source defaults are `lambda = 0.30` and `D_max = 60` days.
- `PriorityScore = min(100, BaseScore * W)`.
- Priority bands are Critical 80–100, High 60–79, Medium 40–59, and Low 0–39.
- **FR-ELIG-1:** The system shall apply the approved eligibility rules and
  produce an eligibility recommendation and calculate each case's priority
  score. Manager reviews the eligibility recommendation and
  makes the final eligibility decision. Manager may
  override the recommendation only with a mandatory reason. Preserve both the
  original recommendation and final decision and their history. Eligibility
  and priority remain distinct; an eligible case can wait for funds without
  losing eligibility or priority.
- **FR-SC-1:** Scores shall be computed automatically from verified inputs
  and recomputed when applicable verified inputs change.
- **FR-SC-2:** Every result shall retain its component breakdown, inputs used,
  BaseScore, waiting days, W, PriorityScore, and rule version.
- **FR-SC-3:** The original specification requires an authorized administrator
  to configure weights, threshold, point values, waiting factor, and maximum
  wait without redeployment. The approved governance workflow (see Section 16.5)
  resolves this to: Manager creates or edits a Draft rule set, and Auditor
  reviews and records an outcome with comments. An Approved review immediately
  activates that version; a Rejected review leaves the current active version
  unchanged. Super Admin receives no scoring permission by implication, and the
  Auditor cannot create or edit a rule set.
- **FR-SC-4:** Scoring shall be deterministic and independently testable, with
  documented cases for each priority band.
- **FR-SC-5:** Users shall not manually override a score. Corrections shall be
  made through input or rule changes and audited.
- **FR-SC-6:** Scoring-parameter changes require an explicitly approved
  administrative workflow and audit trail. No role may silently change a
  calculated priority score.
- **FR-SC-7:** The system shall reject a rule set with weights outside `[0, 1]`
  or whose sum is not `1.00`.
- **FR-SC-8:** Each saved rule set shall create a new version. Only one version
  shall be active at a time; historical results shall retain the version used.
  Whether open cases are recalculated after a rule change requires an approved
  decision.
- **FR-SC-9:** A daily job shall update waiting-time-dependent priority.
  BaseScore changes only when applicable case inputs or scoring rules change.
- **FR-SC-10:** Each result shall persist BaseScore, waiting days, W, and
  PriorityScore.

**Resolved scoring decisions (implemented):**

- The component formulas above are final and are implemented as pure functions
  in `SANAD.Domain.Scoring`.
- Weights, poverty threshold `T`, point values, `lambda`, and `D_max` come from
  the active, approved scoring rule set. Each weight must be in `[0, 1]` and
  the four weights must sum to exactly `1.00`.
- `T`, `lambda`, and `D_max` must be positive; `D_max` is at least one day.
- Priority bands are applied after the priority score is rounded, so the band
  always matches the displayed number.
- Family size below 1 is rejected. Income after rent below zero counts as zero.
  Zero income with medical spend produces the maximum medical burden factor.
- Scores are persisted with their inputs, component scores, `BaseScore`,
  waiting days, `W`, `PriorityScore`, and rule version. Recalculation creates
  a new result only when the outcome or the rule version changes.
- Manager creates or edits a Draft rule set, and Auditor records the review
  outcome. An Approved review activates the new version and deactivates the
  previous version; a Rejected review leaves the active version unchanged.
  Exactly one version remains active. The Auditor cannot create or edit a rule
  set.
- Manual score overrides are not available.

Tie-breaking between equal priority scores is resolved and implemented. Needs and
payout funding requests are served by descending `PriorityScore`, then by the
older record (`CreatedAt`), then by the record identifier as a stable final key.
The rule is deterministic, and tests cover the older-record and identifier
cases. Family identity is never part of the ordering.

### 5.5 Specific needs and valuation

- **FR-NEED-1:** A family may request a specific need in addition to general
  financial assistance.
- **FR-NEED-2:** The Valuation/Field Officer shall assess and set a fair price
  for each specific need.
- **FR-NEED-3:** Specific needs shall be funded from monetary donations
  through the allocation process; the charity, not the donor, purchases the
  item.
- **FR-NEED-4:** The system shall track the funded amount against the approved
  estimated price and close a need when fully covered.
- **FR-NEED-5:** The system shall prevent overfunding or redirect excess
  allocation to the general fund.

The approved ERD records need status values `Open`, `Funded`, `Purchased`, and
`Closed`. The rules governing status transitions, price changes, reopening,
and excess-fund handling remain unresolved.

### 5.6 Donations and payment integration

- **FR-PAY-1:** Donors shall be able to make online monetary donations using a
  payment gateway that supports the approved channels.
- **FR-PAY-2:** Raw card data shall not pass through or be stored on SANAD
  servers. Use the gateway's hosted checkout or iframe and retain the
  transaction reference and status.
- **FR-PAY-3:** The intended authenticated and guest payment flow is: create a
  Pending donation with the applicable Donor/category/guest receipt fields,
  send the donor to the gateway, receive the gateway webhook, verify its HMAC
  signature, then mark the payment Succeeded or Failed.
- **FR-PAY-4:** Webhook processing shall be idempotent. Replaying a gateway
  transaction reference shall not credit a donation more than once.
- **FR-PAY-5:** Authenticated Donors may contribute to a general fund or an
  approved donation category, such as Education or Health. Guest donors may
  contribute to the general fund only and cannot select a category. In
  `DONATION`, null `CategoryId` means general fund; a non-null category is an
  approved donation category. Guest donations have null `DonorId` and
  `CategoryId`, and a separate guest receipt email. Neither path shall choose
  or see a beneficiary case.
- **FR-PAY-6:** An operating fee may be configurable. If enabled, it shall be
  shown transparently before payment.
- **FR-PAY-7:** Failed or abandoned payments shall expire after 30 minutes.
  Refunds shall be supported and recorded.
- **FR-PAY-8:** Every donation, fee, allocation, payout, and refund movement
  shall be recorded in the immutable financial ledger within the approved
  transaction boundary.
- **FR-PAY-9:** Payouts shall follow the three-step workflow in Section 5.8.
- **FR-PAY-10:** Donors and guest donors shall be able to receive a receipt for
  each successful payment. Donors may download their own PDF receipts; guest
  receipts are sent to the email address provided for the donation.
- **FR-PAY-11:** Payment and payout state changes shall follow the approved
  state machines; a returned payout shall include the Auditor's reason.
- **FR-PAY-12:** Before approving a payout, the Payout Auditor shall check
  approved payout requirements, including verified-document completion,
  existence of a score, approved need price or ceiling, and absence of a
  duplicate payout for the same period. Access to underlying documents,
  scoring details, or beneficiary identity information is not implied by this
  checklist and requires explicit approval.
- **FR-PAY-13:** Only an audit-approved payout may be executed by the Treasurer.
  Its amount shall be locked after audit; changing it restarts the approval
  chain.
- **FR-PAY-14:** Each payout approval step shall record actor, decision,
  comment, and timestamp.

The original proposal names Paymob or Fawry for Egyptian payments and Stripe
as an optional international provider. These are candidates, not a selected
provider. Payment integration remains required for V1.

**UNRESOLVED — REQUIRES DECISION:** choose the production gateway(s), supported
payment methods, refund and reconciliation behavior, currency and amount rules,
fee activation and calculation, webhook retry/error responses, and the
definition of a duplicate payout period.

### 5.7 Fund allocation and financial integrity

- **FR-ALL-1:** Authenticated Donors shall contribute to the general fund or
  an approved category. Guest donations shall target the general fund only,
  with no donation category or Donor account association. Neither path shall
  browse, search, or select cases.
- **FR-ALL-2:** Confirmed donations shall be allocated to eligible verified
  cases and needs in descending PriorityScore order under the approved
  allocation policy.
- **FR-ALL-3:** Each allocation shall link the donation to a case and,
  optionally, a specific need so impact can be reported without revealing
  beneficiary identity.
- **FR-ALL-4:** Allocation shall be transactional and shall never exceed the
  remaining approved need amount.
- **FR-ALL-5:** Stock and item-donation tracking are out of scope.
- **FR-ALL-6:** Eligible cases are considered for allocation in descending
  priority order under the approved allocation policy. The system may
  automatically allocate available funds only under approved allocation rules
  and safeguards. Automatic allocation must prevent duplicate allocations,
  over-allocation, and concurrent allocation conflicts.
- **FR-ALL-7:** Automatic allocation does not authorize or execute a payout.
  Allocation and payout are distinct financial workflow stages.
- **FR-ALL-8:** Each need is assessed and tracked separately. Partial
  assistance is permitted only when the Validator explicitly records that the
  need is suitable for partial assistance and gives a reason. Do not
  automatically split every need. When full assistance is required, record
  why partial assistance is unsuitable.

The approved contract additionally requires `DONATIONALLOCATION.CaseId` and
requires an associated `SPECIFICNEED` to belong to that same case.
`LEDGERENTRY` shall reference exactly one of Donation, Allocation, or Payout,
with the `EntryType` mapping in
[`../integration/module-contracts.md`](../integration/module-contracts.md).
These integrity requirements do not define accounting semantics or amount
signs.

**UNRESOLVED — REQUIRES DECISION:** define category-to-fund eligibility,
allocation scheduling and ordering beyond PriorityScore, transaction and
concurrency behavior, treatment of unallocated balances, and how refunds or
overfunding affect previously recorded allocations and ledger entries.

### 5.8 Payout authorization, approval, and execution

Payout methods listed in the source are Bank, Wallet, and Cash. The intended
approval sequence is:

1. Manager authorizes a payout: `Requested -> Authorized`.
2. Payout Auditor approves it (`AuditApproved`) or returns it to the Manager
   with a reason (`Returned`).
3. Treasurer executes only an audit-approved payout, records the transfer
   reference, and marks it `Executed`.

The approved ERD also lists `Failed` as a payout status. The three roles must
remain separate for each payout: no user may perform multiple approval steps,
and a Manager cannot execute a transfer. The approved amount is locked after
audit; any approved amount change restarts the chain.

Automatic allocation never automatically authorizes or executes a payout.
Every payout follows Manager authorization → Payout Auditor review → Treasurer
execution. Payout Auditor responsibilities are limited to the assigned audit
step, and Treasurer responsibilities are limited to executing a properly
authorized and audited payout. Do not grant either role unrelated module
permissions or infer access to beneficiary identity information.

Manager authorization is required for every payout in the approved workflow.
**UNRESOLVED — REQUIRES DECISION:** define status transitions
for failed, returned, retried, or cancelled payouts; define how cash handover
is evidenced; define when a payout is considered executed; and confirm the
meaning of the source's "duplicate payout in the same period" rule.

### 5.9 Notifications

- **FR-NOT-1:** Send notifications only after the triggering event is
  confirmed.
- **FR-NOT-2:** Source events include successful donations, case verification
  or rejection, payout approval or return, payout execution, a specific need
  becoming fully covered, and monthly reminders.
- **FR-NOT-3:** In-app notifications and email are the supported channels for
  this implementation. SMS is explicitly out of scope and is not implemented.
- **FR-NOT-4:** Donor impact messages shall describe effects in general terms
  and shall never disclose family-identifying details.
- **FR-NOT-5:** Use a notification outbox processed in the background, with
  retries and exponential backoff. Failures shall be logged and visible to
  the Manager.
- **FR-NOT-6:** The original specification calls for editable Arabic and
  English templates; English support remains subject to Section 2.5.
- **FR-NOT-7:** Each notification shall record its status (`Queued`, `Sent`,
  or `Failed`), timestamp, and channel.
- **FR-NOT-8:** Users may opt out of non-essential messages. Transactional
  receipts shall still be sent.
- **FR-NOT-9:** After gateway confirmation, the donor shall receive an email
  receipt and an impact message.
- **FR-NOT-10:** If the donation has already been allocated, the impact
  message shall describe the actual effect in general terms. Otherwise, it
  shall provide an overall impact summary, such as families supported that
  month, total funds distributed, or spending by category.
- **FR-NOT-11:** When allocated funds are later paid out or spent, send a
  follow-up message about the general impact without family-identifying
  details.

The approved notification contract adds the exact type/reference mappings for
`DonationImpact`, `PayoutImpact`, `CaseStatus`, `SpecificNeedCovered`, and
`MonthlyReminder`. Exactly the reference required by the type shall be set;
unrelated references shall be null. `MonthlyReminder` has no business
reference.

**Implemented notification decisions:**

- Each user may opt out of email per notification type. The choice is stored
  per user and type, and it is enforced when a notification is published and
  again at delivery. An in-app copy is always kept, so the inbox stays complete.
- The outbox worker processes queued notifications with a bounded retry and
  backoff schedule, and the Manager dashboard reports failed notifications.
- SMS dispatch is out of scope. No SMS provider, SMS template or SMS delivery
  path is implemented.
- Notification templates are not implemented. Template editing is therefore
  not exposed, and no arbitrary template content is rendered.

**UNRESOLVED — REQUIRES DECISION:** template-editing permission and the allowed
template variables, the email provider, the exact channel choice per event,
the final retry limits and backoff schedule, opt-out exceptions, and
notification retention/archival.

### 5.10 Dashboard reporting

Reporting is delivered inside the application as a live Manager dashboard. It
replaces the earlier PDF proposal: PDF files, downloadable report files,
exports, stored report files, download history, and report hashing are out of
scope.

- **FR-REP-1:** `GET /api/reports/dashboard` returns one Manager summary
  computed from persisted data. Nothing is hardcoded, sampled or exported.
- **FR-REP-2:** The summary covers cases and families, donations and refunds,
  allocation and funding, payouts, specific-need funding, documents,
  notifications, audit activity, and the operational work that needs attention.
- **FR-REP-3:** An unfiltered request returns the overall summary. The optional
  `from` and `to` bounds are UTC; `from` is inclusive and `to` is exclusive.
  The period filters each record by its own creation timestamp, and cases use
  `SubmittedAt`. A count always describes the current status of the records
  inside the period. A start that is not earlier than the end returns `400`.
- **FR-REP-4:** Financial totals follow the ledger and allocation rules.
  Succeeded donations exclude pending, failed and refunded donations. The
  unallocated pool is `Amount - FeeAmount - allocations + releases` per
  succeeded donation, floored at zero. A refunded donation is counted once.
  Allocated, consumed and reserved amounts are reported separately.
- **FR-REP-5:** The dashboard is restricted to the Manager role on the server.
  It never returns family identity, National IDs, document content, or donor
  contact data, and frontend visibility is not authorization.
- **FR-REP-6:** The Manager home page shows the summary with overall,
  current-month, previous-month and custom-range filters, in Arabic RTL.
- **FR-REP-7:** An empty database returns a valid zero-valued summary.

**UNRESOLVED — REQUIRES DECISION:** dashboard access for any other role is not
approved and remains denied.

## 6. Business rules and formulas

This section gathers rules that govern more than one endpoint or module. A
listed rule remains subject to any explicit unresolved marker above.

1. Identity and case data shall be protected server-side, not only hidden in
   the user interface, and returned only to explicitly authorized roles for
   approved purposes.
2. A donor contributes money to a fund or category and never selects or
   browses a case.
3. An unverified case is ineligible for scoring for publication and aid.
4. Manual score overrides are prohibited. Score changes arise from approved
   input corrections or a new scoring-rule version and must be audited.
5. Allocation must be atomic, must not overfund a need, and must enforce that
   a targeted need belongs to the allocation's case.
6. Financial movements are recorded in an immutable ledger. The original
   specification requires transactions but does not define accounting signs,
   balancing rules, or all rollback behavior.
7. Payout approval is separated among Manager, Payout Auditor, and Treasurer.
   The amount is locked after audit; a changed amount restarts approval.
8. A single user may not act in more than one approval step of the same payout.
9. Notification and report content must not expose family identity to roles
   that are not permitted to see it.
10. Ordinary soft deletion is selective. Financial, audit, status-history, and
    approval history must not be physically deleted through normal operations.
11. Scoring formulas and weights shall be versioned. Historical results retain
    the rule version used to calculate them.
12. Scoring formulas, component formulas and parameters are resolved and
    implemented as described in Section 5.4. Every saved result keeps the rule
    version that produced it.

## 7. Data and integrity requirements

The approved entity inventory, attributes, and cardinalities are maintained in
the canonical [SANAD ERD](../architecture/sanad_erd.mermaid) and
[module contracts](../integration/module-contracts.md). The following
requirements explain the relevant data behavior without duplicating the full
ERD.

### 7.1 Original data requirements

- **DR-1:** Foreign keys and indexes shall enforce approved relationships and
  support lookups, including unique National ID hash and indexes for case and
  status fields.
- **DR-2:** User-role relationships shall use the composite relationship
  defined by ASP.NET Core Identity. The project shall not create a duplicate
  `USERROLE` table or replace Identity's schema.
- **DR-3:** Family identity data shall be stored separately from case workflow
  data and linked only by an internal identifier. Case queries shall not expose
  the identity profile except to explicitly authorized roles for approved
  purposes; Manager family identity access is limited to Section 4.2, Document
  Reviewer identity access is limited to Section 4.3, and permissions for Payout
  Auditor and Treasurer remain unresolved as stated in Section 4.
- **DR-4:** National ID and contact data shall be encrypted at rest. National
  IDs shall use AES-256-GCM.
  Duplicate detection shall use HMAC-SHA-256 with a dedicated secret key
  separate from the encryption key. Store the ciphertext and HMAC hash, and
  enforce a unique database index on `NationalIdHash`. Keys shall be supplied
  through .NET User Secrets or environment variables during development and a
  secure secret-management service in production. Keys shall never be
  committed to Git, stored in the database, exposed to the frontend, or logged.
  Decryption shall occur only in the backend after authorization. Encryption
  keys shall support rotation; HMAC-key rotation shall regenerate hashes for
  existing records.
- **DR-5:** Monetary values shall use decimal precision equivalent to
  `decimal(18,2)`. EGP is the currency in the original specification; the
  final currency policy remains unresolved.

### 7.2 Ownership, identifiers, and cardinality decisions

- **DR-6:** Module 1 owns family, family-member, case, case-survey,
  case-status-history, and append-only case-approval data.
- **DR-7:** Module 2 owns document, scoring-rule-set, scoring-result, and
  specific-need data.
- **DR-8:** Module 3 owns donor, donation-category, donation, and payment-
  transaction data.
- **DR-9:** Module 4 owns donation-allocation, ledger-entry, payout, and
  payout-approval data.
- **DR-10:** Module 5 owns notification-outbox, report, and audit-log data.
- **DR-11:** ASP.NET Core Identity is the sole source of authentication users,
  roles, and user-role relationships. `DONOR` is a business record linked to
  an existing Identity user; it is not an authentication table.
- **DR-12:** Identity IDs remain strings. Business entity primary keys remain
  GUIDs. Every business foreign key that references an Identity user uses a
  string.
- **DR-13:** A National ID is a unique identifying attribute, not a business
  primary key. Business entities use the GUID keys in the approved ERD.
- **DR-14:** The case survey is one-to-one with its case in the approved ERD.
  A family has one or more family members; a family may have zero or more
  cases. Follow the remaining cardinalities in the approved ERD.
- **DR-14a:** `FAMILY.PrimaryBeneficiaryUserId` is a required, unique string
  foreign key to the existing Identity `USER.Id`. It references a user with
  the Beneficiary role. A Beneficiary account may remain without a family only
  while in `Pending Onboarding`; normal Beneficiary features are denied in that
  state. The onboarding operation atomically creates the family and supplied
  members, links the family to the user, and marks onboarding complete. Each
  completed Beneficiary account owns exactly one family, and each family has
  exactly one primary Beneficiary. Do not create a duplicate user entity;
  `FAMILYMEMBER` remains owned by and related to `FAMILY` as defined by the ERD.
- **DR-14b:** `DONATION.DonorId` is nullable and references `DONOR` when
  non-null; null means guest donation. `DONATION.CategoryId` is nullable; null
  means general fund, and non-null references an approved donation category.
  Guest donations require `GuestReceiptEmail`, and must have null `DonorId`
  and `CategoryId`. Authenticated donations have a `DonorId` and no
  `GuestReceiptEmail`; their nullable `CategoryId` selects a category or the
  general fund.
- A family may have only one active case at a time (`Draft`, `PendingReview`,
  `Verified`, `Rejected`, or `Paused`). `Closed` and `Withdrawn` are
  terminal/non-active. The approved lifecycle, rejection resubmission, and
  pause/resume behavior are defined in Section 5.2 and recorded in the canonical
  ERD and module contracts.

### 7.3 History, ledger, allocation, and notification integrity

- **DR-15:** Case status history, case approvals, and payout approvals are
  immutable historical records. Audit records are generic, append-only records
  using controlled entity names and identifiers; they shall not add a foreign
  key for every business entity.
- **DR-16:** A ledger entry shall have exactly one populated source reference:
  Donation, Allocation, or Payout. `EntryType` must match that reference:
  `Donation`, `Fee`, and `Refund` use Donation; `Allocation` uses Allocation;
  `Payout` uses Payout.
- **DR-17:** An allocation requires a case reference. If it references a
  specific need, that need must belong to the same case.
- **DR-18:** A notification must have a required Identity recipient and
  exactly the business reference required by its type. All unrelated
  references must be null; a monthly reminder has no business reference.
- **DR-19:** Notification delivery history shall be preserved. No additional
  delivery-attempt entity is specified by the approved module contract.
- **DR-20:** For entities marked soft-deletable in the approved ERD,
  `IsDeleted = true` requires a deletion timestamp, and `IsDeleted = false`
  requires a null deletion timestamp. A deleting user ID may be null for
  system-initiated deletion.
- **DR-21:** Soft deletion applies selectively as defined by the approved ERD.
  Financial records, audit records, case-status history, case approvals, payout
  approvals, case surveys, and other entities without soft-delete fields shall
  not be physically deleted through normal operations. No cascade physical
  deletion shall erase related history.
- **DR-22:** A family has at most one active case at a time (`Draft`,
  `PendingReview`, `Verified`, `Rejected`, or `Paused`). Each case retains its
  own history, assessment, needs, and priority. A rejected case is returned to
  `Draft` and resubmitted as the same case; `Closed` and `Withdrawn` are not
  active.
- **DR-23:** Donations remain financial records regardless of donor type.
  Payment transactions, confirmations, receipts, and ledger tracking apply to
  both authenticated and guest donations. Guest status does not imply a
  placeholder Donor account.
- **DR-24:** Family deactivation and reactivation are immutable audit events.
  The event record shall capture the family ID, actor, event time, action, and
  the deactivation reason. `FAMILY.DeactivationReason` supports the current
  deactivation state only and is cleared on reactivation; it is not the
  historical record.

**UNRESOLVED — REQUIRES DECISION:** define National ID canonicalization before
HMAC calculation, key identifiers and rotation procedures, retention/erasure
rules, and handling of a deleted member's unique hash. National ID structural
validation details remain unresolved under FR-ID-2.

**UNRESOLVED — REQUIRES DECISION:** the ERD requires `AUDITLOG.UserId`, while
the module contract notes that system-generated audit events may have no user
and leaves nullability unresolved. Resolve this without changing the ERD
arbitrarily. Retention and privacy-erasure rules for audit values, files,
reports, notifications, and soft-deleted personal data also remain open.

## 8. Non-functional requirements

- **NFR-1 — Security:** All traffic shall use HTTPS/TLS. JWT access tokens
  shall have a 15-minute target lifetime and refresh tokens shall rotate.
  Apply OWASP Top 10 mitigations and rate-limit login and OTP endpoints.
- **NFR-2 — Privacy:** Family identity and documents shall be protected by
  server-side authorization and automated tests that enforce the approved
  least-privilege boundaries in Section 4. Manager access is limited to the
  explicitly approved family identity scope in Section 4.2; Document Reviewer
  identity access is limited to the verification scope in Section 4.3; Payout
  Auditor and Treasurer identity-data access remains denied until approved.
  Tests shall assert that internal identifiers are not returned and that needs,
  scoring/ranking, financial, and unrelated case data are excluded from these
  scopes.
- **NFR-3 — Performance:** The original target is 95% of API calls under
  800 ms for 500 concurrent users, and PDF reports under 10 seconds for
  10,000 rows. Workload and measurement method require validation.
- **NFR-4 — Reliability:** The original targets are 99.5% uptime and daily
  backups. Payment and payout operations shall be atomic at approved
  transaction boundaries. Confirm operational feasibility and recovery
  objectives.
- **NFR-5 — Auditability:** Financial actions, role changes, and case-state
  changes shall be logged. Audit and historical records shall be immutable
  through normal operations.
- **NFR-6 — Maintainability:** The system shall follow the confirmed Clean
  Architecture decision. The original target is at least 70% unit-test
  coverage for Domain and scoring logic.
- **NFR-7 — Usability and accessibility:** The interface shall be responsive,
  accessible, and support Arabic RTL. The original source asks for Arabic and
  English; English remains unresolved under Section 2.5. WCAG 2.1 AA is a
  source target "where practical"; confirm the acceptance scope.
- **NFR-8 — Scalability:** API instances should be stateless. Background
  processing must support the scheduled and retry workloads in Section 9.
  This does not authorize a microservices architecture.
- **NFR-9 — Compliance:** The system shall be designed toward alignment with
  Egypt's Personal Data Protection Law (Law 151/2020), subject to legal
  review.
- **NFR-10 — Input validation:** All external input shall be validated and
  invalid requests rejected safely and consistently.

**Implementation note for NFR-10:** the original names FluentValidation. The
current backend instructions specify request DataAnnotations with API model
validation and re-checking application invariants. This requirement concerns
validation behavior; follow the current backend convention unless the project
approves a change.

**UNRESOLVED — REQUIRES DECISION:** confirm performance load profiles, uptime
measurement, backup and recovery targets, test-coverage measurement, WCAG
acceptance scope, and whether a worker may run as a separate process while
remaining part of the same modular application.

## 9. External integrations and interfaces

### 9.1 Payment

The system shall integrate with a payment gateway for donations and refunds.
The original names Paymob and Fawry as Egyptian-supported options and Stripe
as an optional international option. No production provider is selected.
Gateway-hosted checkout, HMAC-verified webhooks, idempotency, and no handling
of raw card data are required as described in Section 5.6.

### 9.2 Email and SMS

Email and SMS delivery are required for V1. The source names SMTP/SendGrid for
email and Twilio or a local Egyptian provider for SMS. No provider is selected.
Donor email verification is deferred from the MVP to a later phase; optional
phone OTP remains part of the original account requirements. Email delivery
for receipts and notifications remains required where specified. Arabic
templates are required; English templates remain unresolved.

### 9.3 Document storage and PDFs

Proofs shall be restricted to PDF/JPG/PNG, limited to 5 MB each, and stored
outside the web root. PDF generation is required; the source names QuestPDF
and iTextSharp as alternatives but selects neither. Storage provider, retention,
and PDF implementation are not specified by this requirements document.

### 9.4 Database and proposed API groups

SQL Server is the confirmed database. The source proposes API groups:
`/api/auth`, `/api/cases`, `/api/documents`, `/api/scoring`, `/api/needs`,
`/api/donations`, `/api/payments/webhook`, `/api/payouts`,
`/api/allocations`, `/api/funds`, `/api/notifications`, `/api/reports`, and
`/api/admin`.

These are indicative groups from the original specification, not approved
endpoint paths or payload contracts. Exact API contracts must follow approved
use cases and module ownership.

## 10. Background jobs and automated processes

- **BJ-1:** Process queued notifications through the outbox, retry failures
  with exponential backoff, record delivery status, and make failures visible
  to the Manager.
- **BJ-2:** Generate and store monthly reports, with download history.
- **BJ-3:** Expire failed or abandoned pending payments after 30 minutes.
- **BJ-4:** Expire stale draft cases according to a policy that remains to be
  decided.
- **BJ-5:** Recalculate waiting days, W, and PriorityScore daily. BaseScore
  shall not be recalculated by elapsed time alone.
- **BJ-6:** Run allocation over confirmed donations and eligible open
  case/need balances according to the approved allocation policy.
- **BJ-7:** Send monthly payout reminders and perform the proposed monthly
  payout run only as permitted by the approved payout workflow.

**UNRESOLVED — REQUIRES DECISION:** define schedules, time zones, job
idempotency, retry limits, stale-draft duration, job overlap/locking, operational
monitoring, and the relationship between a monthly payout run and individual
Manager authorization. The hosting provider is not constrained.

## 11. Use cases and workflows

These use cases preserve the source workflows. They do not settle the
unresolved rules or API shapes listed elsewhere.

### UC-1 — Donate

1. An authenticated Donor chooses an amount and the general fund or an
   approved donation category. A guest donor provides an amount, payment
   details, and receipt email and is limited to the general fund. No case is
   displayed or selectable in either flow.
2. The system creates a pending donation and presents the approved gateway
   checkout.
3. The gateway reports the result by webhook.
4. The system verifies the signature and processes the transaction
   idempotently.
5. On confirmed success, record the donation/ledger effects and queue a receipt.
   Associate it with a Donor account only for authenticated donations; send a
   guest receipt to the supplied email. Donor impact messages remain
   anonymized.

### UC-2 — Register and verify a case

1. The person selects the Beneficiary public registration path; the system
   assigns the Beneficiary role and does not treat registration as an approval
   for assistance.
2. The Beneficiary registers their family, creates a case with a complete
   survey in `Draft`, submits it (setting `SubmittedAt`), and receives an
   anonymous Case ID for operational tracking.
3. The system validates National IDs and rejects duplicates.
4. The Field Officer reviews/edits only non-identifying assessment information
   while `PendingReview` and records the `FieldAssessment` approval; rejection
   requires a reason and returns the same case to `Draft` for correction and
   resubmission.
5. The Document Reviewer verifies National IDs and documents, handles
   corrections, and records the `DocumentVerification` approval; approval moves
   the case to `Verified`, while rejection requires a reason and moves it to
   `Rejected`. The reviewer records per-need partial assistance suitability as
   applicable.
6. The system records each transition in `CASESTATUSHISTORY` and each decision
   in append-only `CASEAPPROVAL`. Scoring produces the recommendation; the
   Manager records `Eligibility` approval; after allocation and final payout the
   case is automatically `Closed`.

The exact Manager case/document/scoring/financial fields, the exact Payout
Auditor and Treasurer views, and detailed document-verification fields remain
**UNRESOLVED — REQUIRES DECISION** and denied. Approved case reads are
role-scoped under FR-CASE-3; Manager family identity access is approved in
Section 4.2, and Document Reviewer identity-verification access is approved in
Section 4.3.

### UC-3 — Score a case

1. The system loads verified case inputs and the active scoring-rule version.
2. It applies the approved eligibility rules and calculates component scores,
   BaseScore, waiting-time factor, and PriorityScore.
3. It stores the system eligibility recommendation, calculation breakdown,
   inputs, and rule version for auditability.
4. Manager reviews the recommendation and records the final eligibility
   decision. An override requires a reason and preserves both decisions.
5. Eligible cases are considered for allocation according to approved
   priority policy and remain invisible to donors.

Execution is blocked until the conflicting formulas and related scoring
decisions are approved.

### UC-4 — Request and fund a specific need

1. A family requests a specific need.
2. A Field Officer records its assessment and valuation using the assigned
   case reference and only non-identifying information.
3. The Document Reviewer / Validator records whether partial assistance is
   suitable and why, or why full assistance is required.
4. Confirmed donations are allocated without exceeding the remaining need
   amount and only under the approved allocation policy.
5. The charity purchases the item; the system tracks funding and closes the
   need when fully covered.

### UC-5 — Authorize and execute a payout

1. The Manager authorizes a payout.
2. The Payout Auditor performs the assigned audit step and approves or returns
   it with a reason.
3. The Treasurer executes only an audit-approved payout and records its
   transfer reference.
4. Each step is recorded, and a privacy-safe impact notification may be queued.

Do not grant identity-data access to the Payout Auditor or Treasurer unless
that access is explicitly approved. The automatic allocation process never
authorizes or executes this payout.

### UC-6 — Generate a monthly report

1. A scheduled job generates the approved monthly PDF.
2. The report includes required metadata and role-appropriate anonymization.
3. An authorized user downloads it; generation and download history are
   retained according to the approved retention policy.

## 12. Edge cases and failure handling

The system shall handle the following cases without bypassing privacy,
authorization, or financial integrity. Where the source does not define the
outcome, the behavior is unresolved rather than implied.

- Invalid or duplicate National ID; impossible date or unknown governorate
  code.
- A Field Officer attempting data entry that would expose identity contrary
  to the approved role policy.
- Missing, invalid, rejected, or replaced proof; rejection without a reason;
  unauthorized review or document access.
- Scoring with zero family size, zero income, negative income after rent,
  missing survey values, or no school-age children.
- Waiting time at 0, 30, 60, and 90 days; a case rejected while corrections
  are pending; a case resubmitted after rejection.
- Concurrent allocation attempts, a need with no remaining balance, an
  allocation targeting another case's need, and excess funding.
- Replayed, invalidly signed, delayed, failed, or abandoned payment webhooks;
  refund after allocation; gateway timeout.
- Payout attempted out of order, by a user who already performed another
  approval step, with a changed amount, or for a duplicate period.
- Notification-provider failure, repeated delivery, user opt-out, and a
  transaction receipt that must still be sent.
- PDF generation failure, large report volumes, sensitive fields in an export,
  and an expired or unauthorized download.
- Attempts to physically delete financial or historical records.

**UNRESOLVED — REQUIRES DECISION:** define retry exhaustion and recovery for
payments, notifications, jobs, and report generation; user-facing errors and
remediation for each failure; duplicate-payout period; and zero/missing-input
scoring behavior. Do not infer financial rollback or accounting behavior.

## 13. Acceptance criteria

The following acceptance criteria are retained from the original specification.
They are not evidence that the feature is already implemented.

- **AC-01:** A valid 14-digit Egyptian National ID yields the approved birth
  date, gender, and governorate; duplicate IDs across families are rejected.
- **AC-02:** A case cannot be scored for publication or receive aid before it
  is Verified.
- **AC-03:** For approved scoring formulas and inputs, the engine returns the
  documented component breakdown and BaseScore. This criterion is blocked
  until the formula discrepancies in Section 5.4 are resolved.
- **AC-04:** For `D = 0, 30, 60, 90`, the source expects `W = 1.00, 1.15,
  1.30, 1.30` using `lambda = 0.30` and `D_max = 60`.
- **AC-05:** A scoring-rule set with weights not summing to 1.00 or outside
  `[0,1]` is rejected. A valid save creates a new version, and historical
  results retain their original version.
- **AC-06:** API responses, documents, reports, and PDFs enforce the approved
  least-privilege data scopes. Field Officers never receive names, contact
  information, National IDs, or identity documents; Donors and Beneficiaries
  never receive another family's information; Manager receives only the family
  identity scope approved in Section 4.2; Document Reviewer receives only the
  identity-verification scope approved in Section 4.3 and never needs,
  scoring/ranking, financial, allocation, or payout data; neither receives
  `PrimaryBeneficiaryUserId` or `NationalIdHash`; Payout Auditor and Treasurer
  identity-data access remains denied until explicitly approved.
- **AC-07:** A Donor token receives HTTP 403 from case endpoints and cannot
  browse, search, or select cases.
- **AC-08:** A Treasurer cannot execute before Auditor approval, and no user
  can perform two approval steps for the same payout.
- **AC-09:** Replaying a payment webhook does not credit a donation twice.
- **AC-10:** After confirmed donation, the donor receives the approved
  receipt/impact communication, which contains no family-identifying details.
- **AC-11:** The monthly PDF is generated automatically and is downloadable
  by an authorized user.
- **AC-12:** A newly registered Beneficiary may be in `Pending Onboarding`
  without a family and cannot access normal Beneficiary features. Completing
  onboarding atomically creates the family and supplied members, links it to
  the existing Identity user, and marks onboarding complete. The required
  unique `FAMILY.PrimaryBeneficiaryUserId` prevents a family from having
  multiple primary Beneficiary accounts or a Beneficiary from owning multiple
  families.
- **AC-13:** An authenticated donation has a Donor reference and no guest
  receipt email; a guest donation has no Donor or category reference, records
  its guest receipt email, and is treated as general-fund income. Both flows
  preserve payment confirmation and financial ledger records.

Acceptance tests for these criteria must also cover the privacy, integrity,
authorization, and cross-module contracts applicable to the feature.

## 14. Unresolved decisions and consistency register

All entries below are **UNRESOLVED — REQUIRES DECISION** unless a separate
confirmed decision is explicitly stated.

### 14.1 Conflicting source formulas

The two supplied requirement texts disagree on these expressions:

1. **IPC:** `(MonthlyIncome - MonthlyRent) + FamilySize` versus
   `(MonthlyIncome - MonthlyRent) / FamilySize`.
2. **Medical burden M:** `25 * min(1, MonthlyMedicalSpend + MonthlyIncome)`
   versus `25 * min(1, MonthlyMedicalSpend / MonthlyIncome)`.
3. **Education Edu:** `100 * (1 - ChildrenInSchool + SchoolAgeChildren)`
   versus `100 * (1 - ChildrenInSchool / SchoolAgeChildren)`.

The second text provides interpretations suggesting division, but those
interpretations are not an approved decision. Preserve the alternatives until
the source owner/stakeholders confirm the intended formulas. Do not implement
the mathematically plausible expression by assumption.

### 14.2 Roles, cases, and documents

- Approve the eligibility rules and recommendation criteria reviewed by
  Manager, including how the recommendation is represented and preserved with
  the final decision.
- Case access is scoped to the owning Beneficiary through `FAMILY`; `CASE`
  remains linked through its family, and required `CASE.CreatedByUserId` records
  the Identity user who created the case. Do not replace these relationships
  with another ownership mapping.
- Define the exact minimum case/document/scoring/financial fields visible to
  Manager, Payout Auditor, and Treasurer. Manager family identity-data access
  is approved in Section 4.2; Document Reviewer identity-verification access is
  approved in Section 4.3, while the exact document-verification fields remain
  unresolved and belong to Module 2. Identity-data access for Payout Auditor and
  Treasurer remains denied until explicitly decided.
- Module 2's Document Reviewer records the approved `DocumentVerification`
  step through the Module 1 case contract; proof status remains Module 2-owned
  and distinct from case status.
- Case correction/resubmission, survey completeness at submission, and
  transition authorization are approved in Section 5.2; reopening beyond
  same-case rejection resubmission remains unresolved.
- Complete the role/permission matrix for reads, updates, exports, and
  deletion.
- Define document replacement, storage, scanning, retention, and review
  lifecycle.

### 14.3 Scoring

- Approve `T`, point tables, final weights, `lambda`, `D_max`, rounding,
  precision, priority-band boundaries, and tie-breaking.
- Define behavior for zero income, zero family size, negative post-rent
  income, missing inputs, and cases resubmitted after correction; the waiting
  clock begins at successful submission and continues during verification,
  assessment, corrections, and waiting for funds. Decide how the clock behaves
  during an account-deactivation pause.
- Disambiguate the source's use of `D` for disability and waiting days without
  changing the approved formula.
- Decide whether an active rule-set change recalculates open cases and which
  historical values remain immutable.

### 14.4 Identity, language, and data lifecycle

- Confirm English support from the original specification against the
  repository decision that English is unresolved.
- Confirm National ID structure, governorate codes, date validation, and any
  check-digit algorithm before implementing the parser. AES-256-GCM encryption
  and HMAC-SHA-256 duplicate detection with a separate key are approved;
  canonicalization and operational key-rotation procedures remain to be
  finalized.
- Define personal-data retention, erasure, soft-deleted record access, document
  retention, and audit-value redaction.
- Resolve whether system-generated audit events may have null `AUDITLOG.UserId`.

### 14.5 Payments, allocation, and payouts

- Select payment gateway(s), SMS/email providers, supported methods, and
  reconciliation process.
- Decide whether the operating fee is enabled, how it is calculated, and
  treatment of fees/refunds in the ledger.
- Define payment status transitions, webhook response/retry behavior, and
  refund processing.
- Define category-specific fund eligibility, allocation cadence, concurrency,
  rollback, overfund handling, and treatment of unallocated balances.
- Define failed, cancelled, and retried payout behavior. Manager authorization
  is required for every payout under the approved workflow.
- Define accounting semantics, amount signs, cash evidence, and the meaning
  of a duplicate payout in the same period.

### 14.6 Notifications, reports, jobs, and non-functional targets

- Select email/SMS providers and define event-to-channel behavior, retry limits,
  backoff, template editing, opt-out exceptions, and retention.
- Reconcile mandatory immediate email receipts with donor channel preference.
- Define report access, filters, storage, retention, regeneration, and
  sensitive-data rules.
- Define job schedules, time zones, overlap prevention, retry exhaustion, and
  stale-draft expiry.
- Confirm performance and uptime measurement, backup/recovery targets,
  coverage measurement, WCAG acceptance scope, and worker deployment model.
- Confirm that proposed API group names and response contracts meet approved
  use cases; no business endpoint paths are currently approved by the module
  contracts.

### 14.7 Reconciliation with approved project documents

- **Resolved Identity key conflict:** the older supplied ERD assigns GUIDs to
  `USER`, `ROLE`, and their references. The confirmed project decision and
  approved ERD use ASP.NET Core Identity string keys and GUID business keys.
  This requirements document follows the confirmed decision; do not change the
  ERD or create duplicate Identity tables.
- **Canonical schema:** the older embedded ERD is not authoritative. The
  approved ERD and module contracts include current Identity references,
  selective soft deletion, typed notification references, the ledger
  allocation reference, and the approved case workflow. The canonical ERD is
  amended by the recorded `FAMILY.DeactivationReason` and `CASEAPPROVAL`
  decisions below.
- **Family deactivation reason:** the approved ERD originally omitted the
  mandatory reason required by FR-CASE-12 and FR-ROLE-10. The project lead
  approved amending the canonical ERD and module contracts with nullable
  `FAMILY.DeactivationReason` (max 500 characters), required by the deactivation
  API when a Manager deactivates a family. This is not a new case status and
  does not change role permissions. The reason is cleared on reactivation;
  deactivation and reactivation history is retained in the immutable audit
  record under FR-CASE-12 / DR-24.
- **Case approval record:** the canonical ERD, module contracts, and
  requirements add Module 1-owned append-only `CASEAPPROVAL`. It records
  `Id`, `CaseId`, `ActorId`, `Step`, `Decision`, `Comment`, and `DecidedAt` for
  `FieldAssessment`, `DocumentVerification`, and `Eligibility`; rejection
  requires a reason. It preserves decisions separately from
  `CASESTATUSHISTORY`.
- **Manager family identity access:** the project lead explicitly approved
  Manager read access to the full family identity profile in Section 4.2,
  excluding the internal `FAMILY.PrimaryBeneficiaryUserId` and
  `FAMILYMEMBER.NationalIdHash` fields. Payout Auditor and Treasurer
  identity-data access remains unresolved and denied.
- **Document Reviewer identity access:** the project lead approved Document
  Reviewer read access to the family identity profile needed for National ID and
  document verification in Section 4.3. The approval excludes needs assessment,
  scoring/ranking/priority, eligibility recommendations, financial, allocation,
  payout, and unrelated case data. Payout Auditor and Treasurer identity-data
  access remains unresolved and denied.
- **Verification ownership:** the approved workflow keeps `CASE`,
  `CASESTATUSHISTORY`, and `CASEAPPROVAL` in Module 1 and `DOCUMENT` in Module 2.
  The Document Reviewer records the Module 1-owned `DocumentVerification`
  approval; this does not transfer case ownership or grant document, scoring,
  financial, or unrelated case data beyond approved scopes.
- **Validation technology:** the original names FluentValidation; current
  backend instructions specify DataAnnotations and application-level invariant
  checks. The functional requirement is input validation; follow the confirmed
  implementation convention unless an ADR changes it.
- **English localization:** original requirements include English, while
  current project guidance leaves English and additional languages unresolved.
  Arabic remains confirmed; English must be decided explicitly.
- **V1 delivery:** core business features, payment, email, and SMS are required
  for V1, even though provider choices and multiple business rules remain open.
  Requirements are not to be reduced to the currently implemented foundation.

## 15. Traceability and supporting documents

- [Project overview](../project-overview.md)
- [Foundation architecture](../architecture/foundation.md)
- [Approved ERD](../architecture/sanad_erd.mermaid)
- [Module contracts](../integration/module-contracts.md)
- [Team assignments](../team/README.md) and
  [`assignments/`](../team/assignments/)
- [Backend instructions](../../backend/AGENTS.md)
- [ADR-001: .NET 10 LTS](../decisions/ADR-001-dotnet-10-lts.md)

The original supplied text contains `[cite: n]` markers but no accompanying
bibliography or source pages in the repository. Requirement identifiers and
the substantive requirement content are retained; the unresolved formula
discrepancies are recorded above rather than treated as verified citations.

## 16. Implemented notifications, reporting, and audit (implementation note)

This section records how the approved decisions for Notifications, Reports, and
Audit were implemented in the backend. It does not add business policy; where a
policy is still missing it is reported as unresolved in Section 16.7.

### 16.1 Notification channels

`NOTIFICATIONOUTBOX` remains the single notification record and delivery queue.
Both channels are supported: `Email` is dispatched through the outbox worker and
`SMS` remains an approved channel value with no provider. The in-app channel is
the persisted notification row itself: a notification is visible to its own
`UserId`, and read state is stored on the row (`ReadAt`, `IsRead`). No separate
in-app table was added, so history is preserved without duplication.

- Ownership: every inbox read, unread count, and read-state change is filtered by
  the authenticated `UserId` in the database query; the API never loads all
  notifications and filters in memory. Reads for another user's notification
  return `404`.
- Inbox operations: `GET /api/notifications`, `GET
  /api/notifications/unread-count`, `POST /api/notifications/{id}/read`, and
  `POST /api/notifications/read-all`.
- Delivery: `IEmailSender` is the abstraction; `MockEmailSender` is the only
  implementation and a real provider can be substituted without changing the
  worker or the outbox schema. `SMS` delivery failures are recorded, not
  silently dropped.

### 16.2 Retry, attempts, and failure records

- The worker claims due rows inside a short serializable transaction that leases
  the row (`NextAttemptAt` moved forward) and increments `Attempts` before
  dispatching, so a concurrent worker or cycle cannot dispatch the same
  notification twice.
- Failed dispatches keep `Status = Failed`/`Queued` state, persist the
  meaningful `FailureReason` (max 1000 characters), record `LastAttemptAt`, and
  schedule the next attempt with exponential backoff capped by the configured
  maximum, up to a configured attempt limit.
- `SentAt`, `Attempts`, `FailureReason`, and the row itself are retained; no
  attempt history is deleted.

### 16.3 Manager dashboard reporting (V1)

`GET /api/reports/dashboard` (Manager policy only) computes the summary from
persisted data in a single request: family counts, case counts by status,
donation totals including successful and refunded amounts, allocation totals and
unallocated funds, payout counts and executed amounts by status, specific-need
and document operational counts, notification delivery counts, and the audit-log
count. Reports are rendered in the Manager dashboard. PDF generation, downloads,
exports, scheduled reports, and the `REPORT` table are out of V1 scope and were
not implemented.

### 16.4 Audit coverage

Audit writes use the existing `IAUDITLOG` append-only record through one thin
application facade, so no second logging mechanism was introduced. Recorded
events cover case creation/update/approval/rejection/withdrawal, document
upload/verification/rejection/view/download, family identity views, donation and
refund operations, allocation and payout operations, scoring rule-set lifecycle
events, and staff user/role changes. Sensitive reads record that access occurred;
National IDs, passwords, document contents, and free-text personal data are never
stored. `EntityName` uses controlled values and `EntityId` holds the identifier
only. Audit rows are append-only (database trigger) and reading them requires the
`AuditLogAccess` policy, granted to `Manager` and `Auditor` only. Access is
`GET /api/admin/audit-logs` with optional entity, action, and paging filters.

### 16.5 Scoring rule-set governance

Status is derived from persisted review/activation fields rather than a new
status column: PendingReview (no outcome), Rejected (Auditor rejected the
version), Active (Auditor approved and activated the version), or Previous
(activated before, but superseded by a newer version).
A previously reviewed Approved version with no activation record is treated as
PendingActivation for compatibility; the Auditor can either reconfirm approval
to activate it or reject it with comments. Rejection leaves the version inactive
and does not change the current active version.

1. Manager creates (`POST /api/scoring/rule-sets`) or edits (`PUT
   /api/scoring/rule-sets/{id}`) a pending Draft. Editing a pending or rejected
   version clears its earlier review outcome.
2. Auditor reviews (`POST /api/scoring/rule-sets/{id}/review`) and records
   `Approved` or `Rejected` plus mandatory comments; reviewer identity and time
   are stored.
3. An `Approved` review activates that version immediately and deactivates the
   previously active version in the same persistence operation. Until that
   review succeeds, the previous active version remains in use. A `Rejected`
   review does not change the active version.
4. A legacy PendingActivation version may be reconfirmed as Approved or changed
   to Rejected by the Auditor; either review outcome is final until the Manager
   edits the version. Versions are never overwritten: each create produces the
   next version and the full history with responsible users, timestamps,
   outcomes, and comments is retained.

The Auditor cannot create or edit a rule set, and the Manager cannot review.

### 16.6 Authorization summary

| Capability | Manager | Auditor | Other roles |
| --- | --- | --- | --- |
| In-app notifications (own only) | Yes | Yes | Yes (own only) |
| Manager dashboard reports | Yes | No | No |
| View audit logs | Yes | Yes | No |
| Create/edit scoring draft | Yes | No | No |
| Review scoring rule set | No | Yes | No |
| Review and activate an Approved scoring rule set | No | Yes | No |
| Payout authorization/audit/execution | Unchanged | No | Unchanged |

`Auditor` was added to the single role list and to staff administration, and a
dedicated `AuditLogReaders` policy was added. `Auditor` is not a member of
`PayoutAuditor` permissions, and `PayoutAuditor`/`Treasurer` remain without audit
or scoring access.

### 16.7 Unresolved policy gaps

- **Audit-log retention:** no approved retention period or archival policy exists
  in this document. Audit rows are append-only and retained indefinitely by the
  implementation; a retention policy still requires a decision.
- **Notification retention/archival:** still undefined (see Section 15 of the
  module contracts). Read state and failure reasons are retained with the row.
- Notification read state is per user per notification; no digest or
  mark-on-open behaviour was invented.
