# 0009. Link note lines to todos with anchor tokens and server-side occurrence tracking

- Status: Accepted (collision clause superseded by 0020)
- Date: 2026-12-02
- Requirements: FR-32–FR-37, NFR-10
- Related: ADR-0004 (semantics), ADR-0005, ADR-0003, docs/architecture-options.md D4

## Context
ADR-0004 sets the link semantics. We still need a mechanism that survives editing, cut and paste between notes, undo, conflict copies (ADR-0005) and encryption. It must also not depend on the order in which saves arrive. The architecture review found that a naive "one anchor, one note" scheme loses links.

## Options considered
- **Visible token at the end of the line, hidden by the editor, plus occurrence tracking** (chosen).
- **Invisible zero-width marker:** fragile with copy/paste and normalizers. Garbage in exports.
- **Server-side position (offset or line hash):** breaks on edits. Impossible under encryption.

## Decision
- **Token:** `^` + 10 base32 characters, globally unique. A server unique index enforces this, and the server remaps on collision.
- **Data:** `TodoSource(todo_id, primary_note_id, anchor_id, status, revision)` is its own entity, so a note save never bumps the todo's revision. `AnchorOccurrence(note_id, anchor_id)` is replaced in full by every note save, which sends the complete set of anchors.
- **Primary occurrence:** if it disappears and another occurrence exists, that one is promoted. `source_removed` applies only when no occurrence exists anywhere.
- **Duplicates** display as references.
- **Unreadable todos** show "todo not shared" and never relink.
- **Lifecycle:** per the D4 state table (pending, linked, reference, not shared, todo deleted).
- **Undo:** inserting the anchor is in the same undo step as the commit.
- **Conflict copies** create no todos. Their pending lines are created when merged.
- **Encryption boundary:** a `%todo` in a plain note targeting an encrypted workspace is blocked. Moving a linked todo into an encrypted subtree warns that the line stays plain.

## Consequences
- Positive: links survive any order of saves, cut/paste, undo and conflicts. Works under encryption.
- Negative / accepted trade-offs: an extra table. Concurrent commits of "the same" line on two devices create two todos.
- Follow-ups: shared anchor-grammar test vectors (C# parser + JS recognizer). Skeleton acceptance tests for cut/paste across notes, undo and the conflict path.
- Revisit if: the spike shows the editor can't hide tokens reliably.
