# 0004. Note–todo link semantics: the todo owns its state, and the link survives edits

- Status: Accepted
- Date: 2026-12-02
- Requirements: FR-33, FR-34, FR-35, FR-36, FR-37
- Related: ADR-0003, docs/domain-model.md

## Context
The link from a todo back to its note line is central to the product. We had to decide which side owns the todo's text, and what happens when the line or note is deleted or the todo is moved. The anchor format (how a line refers to its todo, e.g. `^t-8f3a`) is a separate decision, made in step 4.

## Options considered
### Text ownership
- **The todo owns its text; the line shows live status (chosen).** Robust, and works with encrypted notes. The line remains a record of what was said.
- **Two-way text sync.** Very convenient, but conflicts are hard, and the server can't rewrite encrypted notes.
- **The note line owns the text.** Simple, but todo titles can't be edited outside the note, which is awkward on mobile.
### Deleting the source
- **The todo survives with status "source removed" (chosen).** Undo restores the link. Deleting a note asks what to do with its open todos.
- **Cascade delete.** Too easy to lose todos with cut and paste.
- **Always ask.** Interrupts note-taking.
### Moving a linked todo
- **Allowed, and the link is kept (chosen).** Readers without access to the note see "source not shared".
- **Not allowed.**
- **Allowed, but the link is dropped.**

## Decision
The todo owns its text and state after creation. The note line keeps its wording, and the editor shows the todo's status (and current title if it differs). Deleting a line never deletes its todo. Linked todos can move anywhere and keep their link.

## Consequences
- Positive: no two-way text sync. Works under E2EE. No accidental data loss.
- Negative / accepted trade-offs: the line and the title can diverge (shown, not reconciled). Todos marked "source removed" can pile up, so a view to clean them up may be needed.
- Follow-ups: decide the anchor format and the parser design (step 4). Define the cut-and-paste behaviour of anchors (moving a line within or between notes).
- Revisit if: users routinely expect a rename to update the note.
