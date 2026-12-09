# ADR-003: Paymob payment gateway

Status: Accepted
Date: 2026-12-03

## Context

ADR-002 selected Paymob behind `IPaymentGateway`, with a fake gateway for development. The Paymob adapter now replaces the fake one when `Payments:Gateway` is `Paymob`.

## Problem

How should Sanad create payments, trust callbacks, record failures and refund through Paymob without losing a confirmed payment?

## Options

- Option A: Paymob Intention API with Unified Checkout redirection, HMAC-verified transaction callbacks, and the refund endpoint.
- Option B: Paymob legacy three-step flow with an authentication token, order registration and payment key.

## Decision

Use Option A.

- Payments: `POST /v1/intention/` authenticated with the secret key. The donor is redirected to Unified Checkout using the public key and the returned client secret.
- Reference: `PaymentTransaction.GatewayRef` stores the Paymob order id, which arrives as `order.id` in callbacks. The new nullable `GatewayTransactionId` stores the Paymob transaction id, which refunds require.
- Callbacks: the `hmac` query parameter is checked as HMAC-SHA512 over the ordered transaction fields documented by Paymob, using the HMAC secret, in constant time.
- Callback handling: pending callbacks and callbacks for child transactions (refunds, voids) are acknowledged and ignored. A failed callback marks the donation Failed.
- Late payment: a successful callback for a donation already marked Failed (declined attempt followed by a successful retry, or payment after expiry) marks it Succeeded, because the money was received. Succeeded and Refunded are never overwritten.
- Refunds: `POST /api/acceptance/void_refund/refund` with the transaction id and the amount in cents.
- Customer data: billing data is sent as configurable placeholders, because Sanad does not store donor phone numbers or addresses in this module.
- Simulation: the development payment simulation is available only when the configured gateway supports it, which Paymob does not.

## Consequences

- Moving from the fake gateway to Paymob is configuration only.
- Credentials live in user secrets or environment variables and are never committed.
- The callback URL must be publicly reachable, so local testing needs a tunnel.
- Field formats were taken from Paymob documentation and must be confirmed against the sandbox before go-live.

## Follow-up

Run an end-to-end sandbox payment and refund, confirm the checkout URL and billing placeholders are accepted, and review the receipt PDF owner with Developer 5.
