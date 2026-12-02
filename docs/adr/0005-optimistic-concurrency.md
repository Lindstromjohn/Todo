# 0005. Optimistic concurrency on every write

- Status: Accepted
- Date: 2026-12-02
- Requirements: NFR-09, NFR-10
- Related: docs/research/sync-and-e2ee.md

## Context
v1 requires a connection, but the same note can be open on two devices. Silently losing meeting notes is unacceptable. Offline sync (later) needs conflict detection that works on encrypted payloads.

## Options considered
### Option A: Reject a stale save (base revision check)
- Pro: nothing is lost. Works on ciphertext. It's the same mechanism later offline sync needs.
- Con: the client needs a compare/merge or conflict-copy UI.
### Option B: Real-time push and locking
- Pro: conflicts are rare.
- Con: needs a real-time channel in v1, and locks go stale.
### Option C: Last write wins
- Pro: trivial to build.
- Con: data loss.

## Decision
Option A. Every mutable entity has an integer `revision`. Writes send `base_revision`. A mismatch returns 409 Conflict, and the client offers compare/merge or saves a conflict copy.

## Consequences
- Positive: one concurrency mechanism now and for later sync.
- Negative / accepted trade-offs: a conflict UI is needed in the skeleton (a minimal conflict copy is acceptable).
- Follow-ups: define per-field merge rules for structured entities when sync is designed.
- Revisit if: real-time collaboration on notes is required (a CRDT would then be needed).
