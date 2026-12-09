# SANAD frontend rebuild: progress

## Part 1 of N: foundation (done)
- Base tree: the root-level project from the uploaded `frontend.zip` (the nested `frontend/` copy was dropped).
- Homepage kept untouched: `src/features/home/*`, `src/app/i18n/*` (language store), tokens, `index.css`, brand assets.
- Removed old implementations: dashboard, manager page, design preview, login page, app layout, old header, coin/curtain shell, old auth/user services.
- New: token store (access token in memory, refresh token in localStorage), API client with envelope unwrapping, single-flight refresh + one retry on 401, normalized `ApiError` (400 field errors, 429 retry-after), `downloadBlob`.
- New: `AuthProvider` (restore session on reload, login, logout via `POST /auth/logout`, beneficiary onboarding check via `GET /families/me`), route guards (`ProtectedRoute`, `RoleRoute`, `CompletedOnboardingRoute`), role landing map, access-denied / not-found pages.
- One language source: `src/i18n/LanguageProvider` now follows the homepage store.

## Part 2 of N: shared shell and auth pages (done)
- `/login`: validation, backend messages (invalid credentials, lockout), 429 cooldown, role landing / onboarding redirect, return-to path.
- `/register`: Donor or Beneficiary only, then signs in with the same credentials and routes to the next step.
- `AppLayout` (sticky header, role-aware nav from `src/app/navigation.ts`, skip link), `UserMenu` (GET /me, language switch, logout), `AuthLayout`.
- Nav lists every planned route per role; links to pages from later parts show Not found until those parts land.

## Part 3 of N: donation flow (done)
- `/donate/guest` (amount + receipt email, fee/currency/expiry summary, id + receipt token kept in sessionStorage, redirect to the returned payment URL), `/donate` (visitors go to guest giving; donors pick a category), `/payments/return` (polls the receipt endpoint; 409 means not confirmed yet), `/receipts/guest/:donationId`, `/dashboard`, `/donor/donations` (status filter), `/donor/donations/:id/receipt`; PDF download sends `lang=ar|en`.
- Shared UI added: `DataState` (loading / error+retry / empty), `StatusBadge`, `Money`, `PageHeader`, table/summary styles, `useAsync`.
- All guessed DTO field names are isolated in `src/types/donations.ts` and `src/services/notificationService.ts`.

## Part 4 of N: beneficiary (done)
- `/onboarding/family` (head of family + optional members; after `POST /families` the session is renewed and the user goes to cases; a retry after a failed renewal never creates a second family), `/beneficiary/family` (details, members, add member, active/deactivated state), `/beneficiary/cases` (list; the new-case action is hidden while a case is active), `/beneficiary/cases/new` (full 12-field survey, saved as a draft), `/beneficiary/cases/:caseId`.
- Case details: survey editable only while Draft (`PUT /cases/{id}/survey`), read-only otherwise; submit (with confirmation), return to draft (Rejected only), withdraw (confirmation + required reason); status history and review steps as returned.
- Documents inside case details: list, upload (type, optional family member, 6 MB limit checked before sending), download own file, replace after rejection (`replacesDocumentId`).
- Shared UI added: `SelectField`, `ConfirmPanel`, workflow status badges (draft / pending review / approved / rejected / withdrawn / verified).
- Guessed contract details are isolated in `src/lib/survey.ts`, `src/lib/familyForm.ts`, `src/types/beneficiary.ts` and `src/services/beneficiaryService.ts`.

## Part 5 of N: document reviewer and field officer (done)
- Document Reviewer: `/reviewer/cases` (queue, paged), `/reviewer/cases/:caseId` (documents: open file, verify, reject with mandatory reason; reviewer-safe needs with the partial-assistance decision; the `DocumentVerification` approval step; status history), `/reviewer/families` (anonymous summaries), `/reviewer/families/:familyId`.
- Field Officer: `/field-officer/cases` (queue), `/field-officer/cases/:caseId` (survey update after the visit while PendingReview and before the assessment is approved; the `FieldAssessment` approval step), `/field-officer/cases/:caseId/needs` (list with read-only price/funding/status, add a need).
- Privacy by construction: the reviewer case page never renders a survey; `ReviewerNeed` has no price/funded/funding fields and its normalizer never reads them (tested); family pages show only the scalar fields the API returns for the role and never assume identity fields (tested).
- Approval step component (`StepDecision`): approve (optional comment) and reject (comment required) both go through a confirmation panel, lock while the request runs, and disappear once the step has a decision or the case is not PendingReview.
- Shared additions: `ConfirmPanel` gained `commentOptional`; `Pager`; `lib/approval.ts`, `lib/genericFields.ts`, `lib/needForm.ts`, `lib/shortId.ts`, `lib/uploadRules.ts`; `services/staffService.ts`; `types/staff.ts`.
- Fixed in earlier code while testing: `toApiError` used the generic ASP.NET title ("One or more validation errors occurred.") instead of the specific field message; field messages now come first. Upload limit changed from 6 MB to 5 MB (Swagger: "PDF, JPG or PNG proof, up to 5 MB") and the file picker accepts only those types. `validateUpload` moved to `lib/uploadRules.ts` (lint).

## Part 6 of N: manager, first half (done)
- `/manager` (overview): `GET /reports/dashboard?from=&to=` with a UTC date range (end day included by sending the next day's start as the exclusive `to`; a reversed range is refused before sending). The response is read generically: one card per returned section, figures with translated or humanized labels, amount-like fields shown as money, a bar chart only for groups of two or more plain counts, tables for arrays. A "needs attention" block links each counted item to its page (`lib/dashboard.ts`); zero counts are hidden.
- `/manager/families` (same anonymous-summary list as the reviewer, no private details opened automatically) and `/manager/families/:familyId` (the Manager's identity view; deactivate with a mandatory reason and reactivate, both behind a confirmation that locks while running).
- `/manager/cases` (queue; a client-side "waiting for review" filter on the current page, since the endpoint has no status filter) and `/manager/cases/:caseId` (case details, survey only if the API returns one, score panel, the `Eligibility` approval step, history).
- Score panel: `GET /scoring/cases/{id}/latest` (404 = no score yet), `POST /scoring/cases/{id}/calculate` behind a confirmation with a required reason. Score, priority band and recommendation are shown as returned; the page states that the score is advice and the decision is the Manager's.
- Shared changes: `FamilyRecord` extracted from `FamilyViewPage`; `CaseQueuePage` got a `manager` variant; `approvalSteps` gained `Eligibility`.

## Part 9 of N: notifications, audit logs, staff administration (done, NOT RUN: see "Verified in Part 9")

### Built
- Notification bell in the header (`features/notifications/NotificationBell.tsx`): a link to `/notifications` with the unread count (capped at 99+). `useUnreadCount` polls `GET /notifications/unread-count` once a minute (`unreadPollMs`), only while the tab is visible; it stops when the tab is hidden and refreshes once when it becomes visible again. A failed count request keeps the last value and shows nothing. The inbox fires `NOTIFICATIONS_CHANGED` after a mark-read so the bell refreshes at once.
- `/notifications` (every signed-in role, no role guard): list with `take`/`skip` paging (20 per page, "full page = maybe more"), an All / Unread-only filter (`unreadOnly`), mark one read, mark all read (button only while the unread count is above 0), empty and error-with-retry states. Notifications are shown as returned (title, body, date, humanized type); no other field is rendered, so nothing identity-like can leak through a generic view.
- Email preferences section on the same page (`GET` / `PUT /notifications/preferences`): one checkbox per type, Save locks while running. The controller says in-app notifications are always kept, and the page says so.
- `/audit-logs` (Manager and Auditor): filters (entity, entity ID, action, from/to date), Apply and Clear, read-only table, `take`/`skip` paging (25 per page). No edit, delete or save controls exist. The `details` field is shown as returned (a string as is, an object as pretty JSON) in an expandable cell, with any other scalar fields of the row beside it (identity-like names are dropped).
- `/admin/staff` (SuperAdmin): list with role and status, create (email, initial password, one role), change role (pick, then confirm), deactivate and activate (confirm). Every action locks while running, shows the server message on failure and reloads the list on success. The signed-in account's own row has no actions (UX guard against self lock-out; the backend decides).
- Shared additions: `services/auditService.ts`, `services/staffAdminService.ts`, `types/audit.ts`, `types/staffAdmin.ts`, `lib/auditFilters.ts`, `lib/staffAdmin.ts`, `lib/notifications.ts`; `notificationService.ts` extended (`type`, unread count, mark read/all, preferences). `AppNotification` gained a required `type` field (nothing else in the tree builds that object).

### Differences between the controllers and the Part 9 prompt / brief
- Staff roles: the swagger summary says "SuperAdmin and public roles cannot be assigned", so the role list is Manager, DocumentReviewer, FieldOfficer, PayoutAuditor, Treasurer, Auditor. **SuperAdmin is never offered** (the prompt only excluded Donor and Beneficiary).
- Password handling: `StaffAdministrationController` shows **no invite or generated-password flow**. The create form asks for an initial password and the server's rules/messages are shown as returned. If the backend actually emails an invite or generates the password, remove that field in `StaffCreateForm.tsx` and `createStaff`.
- Notifications: the controller has everything the brief lists. Two small differences: the `status` query parameter exists, but its values are unknown (it is an outbox status and a bad value is a 400), so the UI does **not** offer a status filter; and the list item is `NotificationOutboxDto`, i.e. the outbox row.
- Audit logs: route and parameters match (`api/admin/audit-logs`, policy `AuditLogAccess` = Manager and Auditor). The controller has no total, so paging is "full page = maybe more". If the backend caps `take` below 25, the Next button would not appear; tell me the cap.
- `GET /admin/staff` has no paging or filters; the page shows the whole list.
- The bell is a link to the inbox, not a dropdown (the brief says "bell and menu"; a dropdown preview can be added if you want it).

### Part 9 assumptions (UNVERIFIED, request/response DTOs are not in the upload)
- `NotificationOutboxDto`: `id`, title from `title`/`subject`, body from `body`/`message`/`content`, date from `createdAtUtc`/`createdAt`, read state from `isRead` or `readAtUtc`/`readAt` (unknown read state is treated as unread), type from `type`/`notificationType`/`eventType`.
- `GET /notifications/unread-count` returns a bare integer (it does: `ApiResponse<int>`); an object with `count`/`unreadCount` is also tolerated.
- Preferences: response items have `type` (or `notificationType`/`eventType`/`name`) and a boolean from `emailEnabled`/`isEmailEnabled`/`emailOptIn`/`isEnabled`/`enabled` (missing = enabled, as the controller says). **Update body guessed: `{ preferences: [{ type, emailEnabled }] }`** (all types are sent). Type names are shown humanized; there is no translation table for them yet.
- `AuditLogDto`: `id`, date from `occurredAtUtc`/`createdAtUtc`/`timestampUtc`/`timestamp`, `action`, `entityName`, `entityId`, actor from `actorEmail`/`actorUserId`/`actor`/..., `details`/`detailsJson`. The date filter sends `fromUtc` as `yyyy-mm-ddT00:00:00Z` and `toUtc` as `yyyy-mm-ddT23:59:59.999Z` (whole UTC days).
- **Privacy question:** the audit `details` text is shown as returned. If the backend does not redact family identity for the Auditor, it would appear here; brief section 6 rule 1 says only the family and the Manager may see it. Please confirm the backend redacts.
- `StaffAccountDto`: `id` (or `userId`), `email`, one `role` (or a `roles` array; several are shown joined), active flag `isActive`/`active`. With no recognizable flag the status shows a dash and both Activate and Deactivate stay available.
- Staff request bodies: activation `{ isActive }` (confirmed: the controller reads `request.IsActive`); **create `{ email, password, role }` and change role `{ role }` are guesses.**
- The `userId` path value is URL-encoded.

## Verified in Part 9
- **The sandbox had no network this time** (`npm ci` fails with ENOTFOUND, and vitest, vite, oxlint, axios, react-router-dom and the React types are not installed), so **`npm ci`, `tsc -b`, `vitest run`, `oxlint src` and `vite build` were NOT run.** The new tests (98 cases in 10 files, counting each.each row) have never been executed.
- What did run: a syntax check of every `.ts`/`.tsx` file in the tree (213 files, 0 syntax errors); a key-parity check of `ar.ts` against `en.ts` (842 leaves each, identical keys, identical `{placeholders}`, every key used by the new code exists in both); and a strict `tsc` pass over the new non-JSX files and (with hand-written React/router/axios shims) the new TSX files, which reported no error in any Part 9 file apart from one shim artifact (an untyped event parameter that the real React types supply).
- Run `npm ci && npx tsc -b && npx vitest run && npx oxlint src && npx vite build` before trusting this part. Most likely failures: a test query that does not match the real accessible names, or a type error the shims could not see.
- Not verified: anything against the real backend.

## Part 8 of N: payouts, refunds, purchases (done)
- `/payouts` (Manager, PayoutAuditor, Treasurer): list `GET /payouts?status=&page=&pageSize=` with a status filter and pager. Each role starts on its own queue (Auditor: `Authorized`, Treasurer: `AuditApproved`, Manager: all). Rows show only the anonymous case ID, amount, method, state and date.
- `/payouts/new` (Manager only): case ID (GUID), amount, optional method, local validation, confirmation, then `POST /payouts`.
- `/payouts/:payoutId`: summary, the approval chain with the payout's position (and a note for returned or failed payouts), approval history, other returned fields, and the role's actions. Actions follow the chain in `lib/payout.ts` (`payoutActions`): Manager authorizes a Requested (or Returned) payout; Auditor approves or returns (reason required) an Authorized one; Treasurer executes (transfer reference required) or marks failed an AuditApproved one, and retries a Failed one; Manager reconciles closure only when the API says it is required. Every action asks for confirmation, locks while it runs, and after success stays hidden until the reloaded payout has a new state (so it is never offered twice); a Refresh button covers a state that did not change.
- Privacy: the Treasurer sees only the case ID, amount, method, state, transfer reference and failure reason (no history, no extra fields). For every role, identity-like fields (family, national, phone, mobile, address, beneficiary, member, head, fullname) are dropped in the normalizer (`isIdentityKey`).
- `/donations` (Manager, Treasurer): `GET /donations?page=&pageSize=` with a pager. Filters (status, category, date range) run on the loaded page only, because the endpoint has no filter parameters; the page says so. Start refund is Manager only (shown on Succeeded donations); resolve refund (confirm refunded / not refunded, reason required) is for both roles and shown on donations whose status mentions a refund other than Refunded.
- `/treasurer/purchases` (Treasurer): complete a purchase by purchase ID and reference (`POST /need-purchases/{purchaseId}/complete`, body `{ reference }`, matching `request.Reference`). The page shows what the server returned and blocks a repeat within the session. It also reads `?purchaseId=` to pre-fill the ID.
- New shared pieces: `lib/payout.ts`, `lib/donationAdmin.ts`, `types/payouts.ts`, `services/payoutService.ts`, `FieldList` (in `features/manager/ResultView.tsx`), workflow stepper CSS (tokens only), more status badges.

### Limitations found in the controllers (not guesses)
- **No purchase list endpoint exists.** `NeedPurchasesController` has only request and complete, and nothing else returns purchases. The Treasurer therefore cannot see pending purchases; the page asks for the purchase ID, which the Manager has to pass on (the Manager page shows the returned purchase, including its ID). This needs a backend endpoint to fix properly.
- **`POST /payouts/{id}/fail` takes no body**, so the brief's "with a reason" cannot be sent; the page confirms and sends nothing. `POST /payouts/{id}/retry`, `POST /payouts/{id}/reconcile-closure` and `POST /donations/{id}/refund` also take no body.
- `POST /donations/{id}/refund/resolve` is allowed for Manager and Treasurer (matches the brief); `POST /donations/{id}/refund` is Manager only.
- Payout and refund state names are not in the controllers; see below.

### Part 8 assumptions (UNVERIFIED, request/response DTOs are not in the upload)
- Payout statuses: `Requested` (from the controller's audit details), `Authorized` and `AuditApproved` (brief); `Executed`, `Returned` (also anything containing "return") and `Failed` are guesses. The filter list uses these six values and the server may reject one. All in `lib/payout.ts`.
- Payout response fields (read tolerantly in `types/payouts.ts`): `id`/`payoutId`, `caseId`, `amount`, `currency`, `method`, `status`, `createdAtUtc`, `transferReference`, `failureReason`; approval history from the first array named `approvalHistory`, `approvals`, `history`, `events`, `timeline` or `workflowHistory`; closure reconciliation from a true flag named `closureReconciliationRequired`, `requiresClosureReconciliation`, `reconciliationRequired`, `needsReconciliation` or `closureFailed`, or a status containing "closurefailed" / "reconciliationrequired".
- Request bodies: create `{ caseId, amount, method? }`; authorize and audit approve `{ comment? }` (or `{}`); audit return `{ comment }`; execute `{ transferReference }`. A wrong field name here would be ignored by the server or cause a 400 that is shown as returned. **A "final payout" flag is not sent** (the controller mentions final payouts but the field is unknown); if the backend needs it on create, tell me the name.
- Refund resolve body `{ confirmedRefunded, reason }` is from the brief. "Not refunded" sends `confirmedRefunded: false`; the meaning of false is assumed.
- Donation statuses: Start refund appears for `Succeeded`; Resolve appears for any status that mentions a refund and is not `Refunded` (the controller records `RefundRequested`). The status filter on `/donations` uses Pending, Succeeded, Failed, Refunded, RefundRequested, Expired.
- The Treasurer is assumed not to need the approval history (brief 4.8 says case ID and amount only). Easy to change in `PayoutDetailPage.tsx` (`treasurerOnly`).

## Verified in Part 8
- `npm ci`, `tsc -b`, `vitest run` (251 tests in 41 files, all passing), `oxlint src` (0 warnings, 0 errors) and `vite build` all ran on this tree. The build still warns that the main chunk is over 500 kB (the `three` removal is planned for Part 10).
- Tests added: role/state action rules, identity filtering, form validation, donation filters and refund state, payout normalizer, payout list/create/detail pages (confirmation, one call per action, reason/reference required, server errors shown, role limits, duplicate prevention), refunds page (Manager vs Treasurer), purchases page, and route guards for the new routes.
- Not verified: anything against the real backend. No payout, refund or purchase call has ever reached a real server.

## Part 7 of N: manager, second half (done)
- `/scoring-rules` (Manager and Auditor): the active rule set on top (`GET /scoring/rule-sets/active`, 404 = none), then every set (`GET /scoring/rule-sets`) with status and Auditor review outcome. `/scoring-rules/:ruleSetId` shows weights, parameters, point tables (pretty-printed JSON), review comment and other returned fields, plus the actions allowed for the role and state (`lib/ruleSet.ts` `ruleActions`): Manager gets edit and approve on a Draft (approve is hidden after a rejected review and carries a warning when no Auditor approval is on record) and activate on an Approved set; the Auditor gets review (approve, or reject with a mandatory comment) on a Draft and nothing else. Every action goes through a confirmation panel and locks while it runs.
- `/scoring-rules/new` and `/scoring-rules/:ruleSetId/edit` (Manager only, drafts only): the four weights, `povertyThreshold`, `waitLambda`, `waitMaxDays` and `pointTablesJson`, with a live total of the weights, local validation (required, numbers of zero or more, whole number of days, valid JSON, weight total) and the server message shown as returned.
- `/manager/allocations`: run the engine (confirmation first; the returned result is shown generically), browse `GET /allocations?caseId=&page=&pageSize=` with a case-ID filter and pager, and release a case's allocations (`POST /allocations/cases/{caseId}/release`, confirmation first; reports the count, 0 = nothing remained).
- `/manager/needs?caseId=`: the case's needs (`GET /needs/cases/{caseId}`); a "Request purchase" button only for funded needs that have no purchase yet (confirmation first), then the purchase the server returned. The Manager case page links here.
- Shared additions: `ResultView` / `RowsTable` (generic display of API results whose field names are unknown), `lib/resultShape.ts`, `lib/guid.ts`, `lib/needPurchase.ts`, `services/rulesService.ts`, `services/allocationService.ts`, `types/rules.ts`, status badge for `Active`.
- Bug found by tests while writing: `DataState` renders nothing for a loaded `null`, so "no active rule set" and "rule set not found" were blank. Those services now return `{ ruleSet: ... }` (same pattern as the score panel).

### Part 7 assumptions (UNVERIFIED, DTOs are not in the upload)
- There is no GET-by-id for rule sets, so the detail and edit pages find the set in the list.
- Rule set response fields: `status` (Draft / Approved / Active, taken from the controller's audit details), `reviewOutcome`, `reviewComment` (also `reviewComments`, `reviewNote`), `name` or `version`, and the field names from the brief. Anything else scalar is shown as returned.
- Request bodies: create and update send the flat numbers plus `pointTablesJson` as a string; review sends `{ outcome: 'Approved' | 'Rejected', comment? }`; approve sends nothing; activate sends `{ confirmActivation: true }` (this one matches the controller, which reads `ConfirmActivation`).
- Weight total: the UI accepts a total of 1 or 100 (`acceptedWeightTotals` in `src/lib/ruleSet.ts`). Tell me the real rule and I will make it exact.
- Allocation run result and allocation rows are shown generically; money is detected by name (`amount`, `fee`, ..., and `allocated` / `released` / `remaining` style names, never counts).
- `POST /need-purchases/needs/{needId}` is sent with `{}` (CreateNeedPurchaseRequest unknown). There is no endpoint that lists purchases, so the page can only show the purchase returned by the request and the need's own status afterwards. A need counts as funded when its status is Funded/FullyFunded or its funded amount covers its price; a status that mentions "purchase" means one was already started.
- Release is described by the controller as a retry for withdrawn cases; the page says so but does not check the case's status.

## Verified in Part 7
- `npm ci`, `tsc -b`, `vite build`, `vitest run` (178 tests in 34 files, all passing) and `oxlint src` (0 warnings, 0 errors).
- Not verified: anything against the real backend.

### Part 6 assumptions (UNVERIFIED, request/response DTOs are not in the upload)
- Dashboard response shape: sections are top-level objects; a needs-attention section has "attention" in its key and holds counts (object, or list of label/count rows). Field names are not assumed; unknown names are humanized.
- Money detection for dashboard fields is by name (amount, fee, price, raised, funded, balance, egp); counts, percents and rates are never shown as money.
- `RecalculateScoreRequest` is `{ reason }`; the reason is required by the UI.
- `DeactivateFamilyRequest` is `{ reason }`.
- Score response fields (`score`, `priorityBand`, `eligibilityRecommendation`, ...) are read tolerantly in `src/types/manager.ts`. Band and recommendation labels are translated only for High/Medium/Low and Eligible/NotEligible; any other value is shown as returned.
- The `Eligibility` approval step name comes from the brief; decisions are `Approved`/`Rejected` as in Part 5.

## Verified in Part 6
- `npm ci`, `tsc -b`, `vite build`, `vitest run` (134 tests in 29 files, all passing) and `oxlint src` (0 warnings, 0 errors).
- Not verified: anything against the real backend.

## Verified in Part 5 (the sandbox could reach npm this time)
- `npm ci`, `tsc -b`, `vite build`, `vitest run` (105 tests in 25 files, all passing) and `oxlint src` (0 warnings, 0 errors) were all run on this tree.
- Not verified: anything against the real backend.

## Earlier note (Parts 1-4 were written without network)
- Parts 1-4 were written without being run; Part 5 ran the full install, type check, tests, build and lint over the whole tree (see above).

## Assumptions to confirm
- Donation request bodies: guest `{ amount, receiptEmail }`, donor `{ categoryId, amount }`.
- Response fields (DTOs not in the upload): checkout `donationId`, `receiptToken`, `paymentUrl` (also tries `checkoutUrl`/`redirectUrl`), `fee`, `currency`, `expiresAtUtc`; donation `status` values like Pending/Succeeded/Failed/Refunded; payment failure is detected from a 409 message containing "fail".
- The payment provider's return URL is assumed to carry no required parameters; the page uses the saved donation, with `?donationId=&token=` as a fallback.
- Refresh/logout request body is `{ refreshToken }` (DTO files were not in the upload).
- A Beneficiary without a family gets 403 or 404 from `GET /families/me`.
- `/register` request body is assumed to be `{ email, password, role }` (no DTO in the upload); server field errors are shown as returned.
- Survey choice values (UNVERIFIED, no enums in the upload): housingType Owned/Rented/Shared/Informal; homeCondition Good/Fair/Poor/Unsafe; providerStatus Employed/Irregular/Unemployed/Disabled/Absent; disabilitySeverity None/Mild/Moderate/Severe. Numeric fields are sent as numbers.
- `POST /cases` and `PUT /cases/{id}/survey` take the flat survey object (the 12 field names from the brief).
- `POST /families` body: `{ headFullName, nationalId, phoneNumber, address, members: [{ fullName, relationship, dateOfBirth }] }`; `POST /families/me/members` takes one member object. Relationship values: Spouse/Son/Daughter/Parent/Sibling/Other.
- Case statuses used by the UI: Draft, PendingReview, Approved, Rejected, Withdrawn. Withdraw sends `{ comment }`. Document statuses: Pending, Verified, Rejected.
- Upload form fields: `type`, `file`, `familyMemberId?`, `replacesDocumentId?` (these match the controller).

### Part 5 assumptions (UNVERIFIED, request/response DTOs are not in the upload)
- `POST /cases/{id}/approvals` body is `{ step, decision, comment? }` with step `DocumentVerification` or `FieldAssessment` (from the brief) and decision `Approved` or `Rejected` (guessed from the controller's audit comment). Constants are in `src/lib/approval.ts`.
- `PUT /needs/{id}/partial-assistance` body is `{ isSuitable: boolean, reason: string }` (Swagger: "records whether partial assistance is suitable for a need and why"). Isolated in `recordPartialAssistance` in `src/services/staffService.ts`.
- `POST /needs/cases/{caseId}` body is `{ description, category, estimatedPrice }`; `category` is sent as free text because the allowed values are unknown.
- `GET /cases` has no `status` parameter in the controller (only `page` and `pageSize`), so the queues send only those and show whatever the backend projects for the role. The brief's `status=PendingReview` is not sent. A full page (20 rows) is taken to mean "there may be a next page" because the response has no total.
- Reviewer/officer response field names (need description/category, partial-assistance flag and reason) are read tolerantly in `src/types/staff.ts`.
