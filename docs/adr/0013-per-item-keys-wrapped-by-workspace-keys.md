# 0013. Encryption key hierarchy: per-item keys wrapped by per-workspace keys

- Status: Accepted
- Date: 2026-12-02
- Requirements: FR-14, FR-21, FR-37, FR-61, NFR-11
- Related: ADR-0003 (this refines its key-scope statement), docs/research/sync-and-e2ee.md, docs/architecture-options.md D8

## Context
ADR-0003 makes encryption opt-in per workspace subtree. Its Context assumed "one versioned key per encrypted subtree". With that, sharing a sub-workspace over-shares the subtree key or forces re-encryption, and moving items is either free or forces re-encryption depending on the scope. Moving todos and notes (triage, FR-37) and sharing sub-workspaces (FR-14) are core actions.

## Options considered
- **A. One key per encryption root:** simple, but sub-workspace sharing over-shares.
- **B. One key per workspace, wrapped by the parent's key:** moving an item between workspaces re-encrypts its content.
- **C. B plus a content key per item, wrapped by its workspace key** (Proton model) (chosen).

## Decision
Option C.
- **Moves:** moving an item or workspace re-wraps one small key and never re-encrypts content. Moving across the plain/encrypted boundary still re-encrypts on the client.
- **Associated data:** `(entity_type, entity_id, key_version)`, not `workspace_id`.
- **Sharing:** the workspace key is wrapped to each member's X25519 public key.
- **Member removal:** creates a new key version.

This supersedes only the key-scope statement in ADR-0003. Its opt-in, per-subtree decision stands.

## Consequences
- Positive: no content re-encryption on moves or sub-workspace sharing.
- Negative / accepted trade-offs: one wrapped key per item. More key-management code (Later).
- Follow-ups: reserve key columns now. Spike NSec on mobile. Key verification against server-side public-key substitution in the sharing design.
- Revisit if: per-item key overhead proves significant.
