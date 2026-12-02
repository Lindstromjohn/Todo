# 0014. GDPR backup erasure: 30-day backup retention plus a deletion journal

- Status: Accepted
- Date: 2026-12-02
- Requirements: NFR-07
- Related: docs/architecture-options.md D8, docs/research/database.md

## Context
Erasure must reach backups. No regulator guidance was found. Server-held per-user keys (crypto-shredding) are possible, but cost more now.

## Options considered
- **30-day retention + deletion journal** (chosen): low cost.
- **Per-user data keys from v1:** immediate erasure, medium cost.

## Decision
Backups are kept for at most 30 days. Every erasure is recorded in a deletion journal stored outside those backups and re-applied after any restore. Data is gone everywhere within 30 days.

## Consequences
- Positive: simple, no key management on the server.
- Negative / accepted trade-offs: up to 30 days of residual data in backups. Opt-in encryption gives immediate effect only for unshared encrypted subtrees.
- Follow-ups: obtain a legal opinion before a commercial launch. Design the restore runbook in phase 3.
- Revisit if: legal advice requires immediate erasure from backups.
