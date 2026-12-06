# SANAD frontend repair

## What changed

- Removed router imports for case and family pages that are not present in this frontend checkout.
- Kept the implemented routes: public home, sign-in, authenticated donor dashboard, authenticated Manager page, and access denied.
- Kept role checks at the route boundary: Donors can open the dashboard; Managers can open the Manager page; other authenticated roles are sent to Access denied until their frontend workflows exist.
- Updated the home redirect to use only implemented destinations and removed the reference to the missing onboarding flag.
- Removed a stale test fixture property and updated routing/login tests to match the pages that exist.

## Run locally

From this directory:

```bash
npm ci
npm run dev
```

Check the production build and tests with:

```bash
npm run build
npm test
```

## Scope note

This archive contains the frontend only. The repository's case and family backend workflows do not mean their frontend pages are already implemented. No placeholder case/family pages or payment flow were fabricated as part of this repair.
