# SANAD role and authorization matrix

Source of truth: `docs/requirements/requirements.md` Section 4, the authorization
policies in `backend/src/SANAD.API/Authorization`, and the controller attributes.
Every rule below is enforced on the server; frontend visibility is not
authorization.

## Account types and staff roles

| Role | Intended responsibility | Permitted reads | Permitted writes | Explicitly prohibited |
| --- | --- | --- | --- | --- |
| Public / guest | Give to the general fund without an account | Own guest receipt with the issued token | Create a guest donation | Donor account creation, category selection, case browsing, any authenticated operation |
| Donor | Give and follow own donations | Own donation history, status, receipt, anonymized impact; own notifications | Create own donation, request nothing else, update own notification preferences | Case browsing or selection, beneficiary identity, allocations, payouts, reports, staff data |
| Beneficiary | Register family and follow own cases | Own family profile, own cases, survey, approvals, history, notifications; never a priority score | Create own family and case, edit Draft survey, submit, withdraw before payout, correct a rejected case | Another family, priority score, case verification, allocation, payout, staff or report data |
| Field Officer | Assess and value cases without identity | `PendingReview` case assessment data without identity; needs of a case | Edit survey assessment inputs, create and price needs, record `FieldAssessment` | Names, contact data, National IDs, documents, family registration, eligibility decisions, financial records |
| Document Reviewer | Verify identity and evidence | Approved identity profile (Section 4.3), documents of verification cases, reviewer-specific need view without price or funded amount | Verify or reject documents with a reason, record need partial-assistance suitability | Needs prices, funded amounts, scoring, eligibility, financial, allocation or payout data |
| Manager | Eligibility, family administration, payout authorization | Approved family identity scope (Section 4.2), case queue, approved case projections, financial summaries, donations, payouts, audit logs, notifications of own inbox | Eligibility decision with reason, family deactivate/reactivate with reason, scoring rule-set create/edit, payout authorization, refund and refund resolution, allocation run, report and dashboard views | Execute a payout, perform two approval steps on one payout, edit a calculated score, staff administration, review or activate scoring rule sets |
| Auditor | Independent review of scoring rule sets and audit trail | Pending and historical rule sets, audit logs, own inbox | Record a rule-set review outcome with comments; an Approved review activates that version | Create/edit rule sets, payout authorization/approval/execution, identity, donor or financial records |
| Payout Auditor | Audit step of the payout workflow | Authorized payouts and their checklist data, own inbox | Audit-approve or return a payout with a reason | Manager authorization, execution, identity data, scoring or case editing |
| Treasurer | Execute approved payouts | Audit-approved payouts, donations for context, own inbox | Execute only an audit-approved payout and record the reference; resolve a refund outcome | Authorize or audit-approve a payout, approve own payout, unrelated module data |
| Super Admin | Staff and system administration | Staff accounts, own inbox | Create staff accounts, change staff role, activate/deactivate staff | Beneficiary identity, cases, documents, donations, allocations, payouts, scoring, reports, audit logs through business endpoints |

## Sensitive boundaries that are tested or enforced

- Document Reviewer cannot read the full need list. `GET /api/needs/cases/{caseId}`
  is Field Officer only; the reviewer uses `GET /api/needs/cases/{caseId}/review`,
  which omits price, funded amount, and status.
- Payout steps are separate. Execution requires a payout already authorized by a
  Manager and approved by the Payout Auditor, and the actor cannot repeat a step
  already recorded for the same payout.
- Super Admin is limited to staff administration. The staff policy is separate
  from all business policies.
- Staff roles assignable through `PUT /api/admin/staff/{userId}/role` are
  `Manager`, `DocumentReviewer`, `FieldOfficer`, `PayoutAuditor`, `Treasurer`
  and `Auditor`. `SuperAdmin` and public roles are rejected.
- Guest giving uses `POST /api/donations/guest` (anonymous) and
  `GET /api/donations/guest/{id}/receipt?token=...`. A guest receipt cannot be
  read without the token issued at checkout.
- Donor receipts are owner-only. Another donor's receipt returns `404`.
- Notification preferences are always read from the access token; there is no
  parameter for another user id.
- `GET /api/reports/dashboard` is Manager only. Auditor, Payout Auditor,
  Treasurer, Beneficiary, Donor and Super Admin receive `403`; a request with
  no token returns `401`. The summary contains no family identity, National ID,
  document content or donor contact data.
- Guest donation and guest receipt endpoints are anonymous by design. A guest
  receipt without the issued token returns `404`, so another guest's donation
  cannot be read or enumerated.

## Unresolved access decisions

- Beneficiary identity-data access for Payout Auditor and Treasurer is not
  approved by the requirements and remains denied.
- The exact case, document, scoring and financial fields visible to Manager
  (beyond Section 4.2) are not defined by the requirements. Dashboard metrics
  are defined in requirements Section 5.10. Dashboard access for any other role
  is not approved and remains denied.
- Template-editing permission is not defined, so template management is not
  implemented in this pass.
