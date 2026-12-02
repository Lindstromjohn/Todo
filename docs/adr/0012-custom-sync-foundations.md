# 0012. Build custom sync foundations now; no sync framework or CRDT

- Status: Accepted
- Date: 2026-12-02
- Requirements: NFR-09, NFR-10, NFR-11, FR-62
- Related: ADR-0003, ADR-0005, docs/research/sync-and-e2ee.md, docs/architecture-options.md D7

## Context
v1 requires a connection, but must allow offline use and sync without a rewrite. With encryption, the server can't merge content. Existing .NET sync frameworks replicate plaintext rows, and CRDT bindings are young and have no mobile binaries.

## Options considered
- **Custom foundations** (chosen).
- **Dotmim.Sync:** plaintext rows.
- **CRDT-first:** immature on .NET.

## Decision
Build now:
- client-generated UUIDv7 ids
- `revision` on mutable entities
- tombstones
- `client_mutation_id`
- one content envelope per entity
- **Change log:** `(seq, scope_id, entity_type, entity_id, revision, op)`. No content. `seq` comes from a per-user counter row, incremented under a row lock inside the writing transaction, so readers never skip a change.
- **Local drafts:** unsaved note buffers are written to a local draft file and restored on start.

## Consequences
- Positive: offline sync and encryption can be added without schema rewrites. A crash never loses typing.
- Negative / accepted trade-offs: one user's writes are serialized (fine at this scale). Under sharing, the counter becomes per shared root.
- Follow-ups: field-level merge rules, the local cache and the outbox are designed with offline mode.
- Revisit if: real-time co-editing of notes is required (then a per-note CRDT).
