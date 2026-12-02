# 0003. End-to-end encryption is opt-in, per workspace subtree

- Status: Accepted (key-scope statement superseded by 0013)
- Date: 2026-12-02
- Requirements: FR-14, FR-50, FR-61, NFR-07, NFR-11
- Related: docs/research/sync-and-e2ee.md

## Context
The brief requires that users can enable end-to-end encryption (E2EE). It's built later, but the architecture must not block it. With E2EE on, the server sees structure (tree, IDs, deadlines, completion, tag references) but not content. The user decided that workspace names are encrypted too, and that encryption is opt-in. Opt-in means two modes coexist: server features such as search work for plain data, while encrypted data needs client-side equivalents.

## Options considered
### Option A: Per workspace subtree
- Pro: matches the sharing unit (sharing is per subtree) and the key scope (one versioned key per encrypted subtree, wrapped for each member). Lets e.g. "Work" stay searchable on the server while "Health" is encrypted.
- Con: moving items across the boundary needs client-side re-encryption. The UI must show which mode a subtree is in.
### Option B: Per account
- Pro: one mode per user, so the model and UI are simpler.
- Con: all or nothing. Shared workspaces between users in different modes get complicated.
### Option C: Decide later
- Pro: no commitment now.
- Con: the key scope affects the schema and the sharing design now.

## Decision
Option A. Encryption is enabled per workspace subtree, and everything beneath an encrypted workspace, including workspace names, is encrypted.

## Consequences
- Positive: features keep working for plain subtrees, and privacy is available where the user wants it.
- Negative / accepted trade-offs: two code paths for content-dependent features (search, export, reminder text). Metadata (tree shape, timing, tag grouping, links) remains visible to the server.
- Follow-ups:
  - Payload envelope on all content fields from the skeleton (NFR-11).
  - The `%todo` parser runs on the client from day one.
  - Design the re-encryption-on-move rules (OQ-03).
  - Document the metadata leaks.
  - Decide the GDPR backup erasure strategy (OQ-04).
  - Spike NSec on Android and iOS before E2EE is built.
- Revisit if: users find per-subtree encryption confusing, or a regulation requires encryption by default.
