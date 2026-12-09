# Module 4 — Payout Rules and API: Proposal for Approval

Status: **proposal, not approved.** Everything marked "Proposed" needs a decision from the
Lead before it is treated as a contract. "Approved" items already come from the ERD or
`requirements.md`.

## 1. Payout workflow

```
Requested --(Manager authorizes)--> Authorized
Authorized --(Auditor approves)--> AuditApproved
Authorized --(Auditor returns, reason required)--> Returned
Returned --(Manager corrects and re-authorizes)--> Authorized      [Proposed]
AuditApproved --(Treasurer executes, reference required)--> Executed
AuditApproved --(transfer failed)--> Failed                        [Proposed]
Failed --(Treasurer retries on the same audited payout)--> AuditApproved   [Proposed]
```

- The first three transitions and `AuditApproved -> Executed` are approved.
- A user may repeat the same step on a payout but cannot hold two different steps of it. Approved.
- Automatic allocation never authorizes or executes a payout. Approved.

## 2. Rules (Proposed)

| Rule | Value |
| --- | --- |
| Maximum payout amount | 6000 EGP (`Payouts:MaxAmount`) |
| Minimum time between payouts for a case | 30 days after the last **executed** payout (`Payouts:MinDaysBetweenPayouts`) |
| Open payouts per case | One. A new payout is refused while the case has a payout that is not `Executed` |
| Payout shape | One full payment per payout, not instalments |
| Amount set by | The Manager, who may lower the requested amount at authorization |
| Case must be | `Verified` with an approved Eligibility decision |
| Auditor checks | Case still eligible, amount within the maximum, case has a score, no payout executed inside the 30-day period |
| Ledger amounts | Always positive. `Donation` is incoming; `Fee`, `Refund`, `Payout` are outgoing |
| Available balance | Donations minus fees, refunds and payouts. Allocations do not reserve money |
| Retry | Same audited payout and amount, no new review. No attempt limit yet |
| Final payout | The Manager can mark a payout as final. Executing it closes the case through `ICaseService.CloseAfterFinalPayoutAsync` |

## 3. Proposed schema additions

| Column | Why |
| --- | --- |
| `PAYOUT.IsFinal` (bool) | Records which payout closes the case |
| `PAYOUT.ConcurrencyStamp` (guid) | Optimistic concurrency, replaced on every state change |

Foreign keys now added: `PAYOUT.CaseId`, `DONATIONALLOCATION.CaseId`, `DONATIONALLOCATION.NeedId`,
`PAYOUTAPPROVAL.ActorId`. `DONATIONALLOCATION.DonationId` and `LEDGERENTRY.DonationId` wait for
Module 3's `DONATION` to be merged.

## 4. Concurrency

- Executing a payout runs the balance check, the status change and the ledger entry in one
  serializable transaction, so two payouts cannot both pass the balance check.
- A payout changed by someone else between load and save is refused with a clear message.

## 5. Endpoints (Proposed paths)

| Method and path | Role | Purpose |
| --- | --- | --- |
| `POST /api/payouts` | Manager | Create a payout request (`caseId`, `amount`, `method`, `isFinal`) |
| `GET /api/payouts?status=` | Manager, PayoutAuditor, Treasurer | List payouts |
| `GET /api/payouts/{id}` | Manager, PayoutAuditor, Treasurer | One payout with its approval trail |
| `POST /api/payouts/{id}/authorize` | Manager | Authorize or re-authorize (optional `amount`, `isFinal`) |
| `POST /api/payouts/{id}/audit/approve` | PayoutAuditor | Approve |
| `POST /api/payouts/{id}/audit/return` | PayoutAuditor | Return to the Manager (`comment` required) |
| `POST /api/payouts/{id}/execute` | Treasurer | Execute (`reference` required) |
| `POST /api/payouts/{id}/fail` | Treasurer | Record a failed transfer |
| `POST /api/payouts/{id}/retry` | Treasurer | Retry a failed transfer |

Responses carry the anonymous Case ID, amount, status, method, reference, `isFinal`, dates and the
approval trail (step, actor, decision, comment, time). They never carry family identity. The exact
fields each role should see are not approved, so all three roles see the same minimal view.
Statuses and methods are returned as strings.

## 6. Not built yet, and why

| Item | Blocker |
| --- | --- |
| Automatic allocation engine, with Manager review of the results | Needs Module 3's `DONATION` on the shared branch. The Manager review would be a read-only list unless a review status column is approved |
| Ledger entry when a donation is confirmed | Module 3 does not write `LedgerEntry` yet. Until it does, the available balance is zero and no payout can be executed |
| Audit log entries for payout steps | Module 5's audit writer is not on the shared branch. `PAYOUTAPPROVAL` already records actor, decision, comment and time for each step |
| Migration | Created on the feature branch after merging `develop` |

## 7. Decisions requested

1. Approve the workflow, including the three proposed transitions.
2. Approve the 6000 EGP ceiling, the 30-day period, and one open payout per case.
3. Approve `IsFinal` and `ConcurrencyStamp`, or name an alternative.
4. Approve the endpoint paths, or give the paths to use.
5. Confirm that Module 3 writes a `Donation` ledger entry when a payment succeeds, and whether
   the amount is gross or net of the fee.
6. Confirm the allocation design and the shape of the Manager review.
