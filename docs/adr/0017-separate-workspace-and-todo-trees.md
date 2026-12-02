# 0017. Keep workspaces and list todos as two separate trees with clear rules

- Status: Accepted
- Date: 2026-12-02
- Requirements: FR-10, FR-14, FR-24, FR-61
- Related: ADR-0013, docs/architecture-options.md D11

## Context
Both workspaces and todos nest. A generic tree is flexible but blurs sharing, encryption and invariants.

## Options considered
- **Two trees with rules** (chosen).
- **One generic node tree.**

## Decision
A workspace is a place: the boundary for sharing, encryption and notes. A list todo is a decomposable task, and its children always live in its workspace. Rule of thumb: if you'd share it, encrypt it separately or put notes in it, it's a workspace. If it's done when its children are done, it's a list. Sharing a single list means promoting it to a workspace (Later).

## Consequences
- Positive: simple invariants. Keys and sharing per workspace.
- Negative / accepted trade-offs: sharing one list needs a promotion step.
- Revisit if: users frequently need to share individual lists.
