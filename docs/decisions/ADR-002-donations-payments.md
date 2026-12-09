# ADR-002: Donations and payments module decisions

Status: Accepted
Date: 2026-12-03

## Context

Module 3 (Donations & Payments) owns `DONOR`, `DONATIONCATEGORY`, `DONATION` and `PAYMENTTRANSACTION`. The ERD defines statuses, keys and uniqueness, but the team documents leave the payment provider, amount and currency rules, state transitions, reconciliation, refunds, authorization and endpoint shapes unresolved.

## Problem

Which provider, rules, authorization model and API surface should the module use so the donation and payment workflow can be built end to end?

## Options

- Option A: Paymob behind an `IPaymentGateway` abstraction, with a clearly labeled fake gateway for development and tests.
- Option B: Fawry only.
- Option C: Both gateways from the start.

## Decision

Use Option A.

- Gateway: Paymob only. All gateway access goes through `IPaymentGateway`. A fake implementation is used for development and automated tests until sandbox credentials are available; it is a documented limitation, not a production path.
- Currency: EGP only.
- Amount limits: minimum 10 and maximum 1,000,000, both configurable.
- Fee: configurable percentage, default 0, rounded to 2 decimals (away from zero) and calculated when the donation is created.
- Lifecycle: Pending to Succeeded or Failed; Succeeded to Refunded. No new status is added.
- Expiry: a background job marks Pending donations older than 30 minutes as Failed.
- Idempotency: webhooks are matched by `GatewayRef`; a replay for a donation already in a final state is acknowledged and ignored.
- `PaymentTransaction.Status` values: Initiated, Succeeded, Failed.
- Refunds: Manager only, through the gateway refund API.
- Authorization: Donor creates donations and reads their own; Manager and Treasurer read all; the webhook is anonymous but must pass HMAC verification.
- Donor record: created on the user's first donation.
- Endpoints: `POST /api/donations`, `GET /api/donations/mine`, `GET /api/donations`, `GET /api/donation-categories`, `POST /api/payments/webhook`, `POST /api/donations/{id}/refund`.
- Cross-module: Modules 4 and 5 read `Donation.Status = Succeeded` directly; no events until requested.
- Table names: `Donors`, `DonationCategories`, `Donations`, `PaymentTransactions`.

## Consequences

- The module can be built and tested without live gateway access.
- Replacing the fake gateway with the Paymob adapter is a configuration and registration change.
- Treating expiry as Failed means abandoned payments cannot be distinguished from declined ones.
- The receipt PDF (FR-PAY-10) is not covered and needs an owner.
- Changing any of these values later requires a new ADR.

## Follow-up

Obtain Paymob sandbox credentials, implement the adapter and HMAC verification against its documented format, and agree the receipt owner with Developer 5.
