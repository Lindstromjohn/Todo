---
name: adr
description: Create, update or supersede an architecture decision record in docs/adr/. Use whenever the user makes or changes a design decision, or asks to "record", "write up" or "ADR" a decision.
---

# Recording an architecture decision

## Steps

1. **Find the next number:** list `docs/adr/` and take the highest `NNNN` plus 1, zero-padded to 4 digits.
2. **Check for overlap:** search existing ADRs for the same topic. If this decision changes an accepted one, don't edit it. Write a new ADR that supersedes it, and set the old ADR's status to `Superseded by NNNN`. Changing the status is the only edit allowed on an accepted ADR.
3. **Write** `docs/adr/NNNN-kebab-title.md` using the template below.
4. **Update the index** in `docs/adr/README.md`: one row per ADR, with number, title, status and date. Create the file if it's missing.
5. **Propagate the change:** update every document the decision affects (`architecture.md`, `domain-model.md`, `requirements.md`, `implementation-plan.md`). Remove the item from `open-questions.md` if this decision resolves it. If a decision changes a settled item in `CLAUDE.md`, update that too and tell the user.
6. **Report** the ADR path and the list of files you changed.

## Template

```markdown
# NNNN. <Decision as a short statement, e.g. "Store note content in the database">

- Status: Proposed | Accepted | Superseded by NNNN
- Date: YYYY-MM-DD
- Requirements: FR-xx, NFR-xx
- Related: ADR-NNNN, docs/research/<topic>.md

## Context
What forces this decision? Keep it to the facts and constraints, in 3–8 sentences.

## Options considered
### Option A: <name>
Pros / cons, in a few bullets each.
### Option B: <name>
...

## Decision
What we chose, in one or two sentences, plus the main reason.

## Consequences
- Positive:
- Negative / accepted trade-offs:
- Follow-ups: concrete tasks or future ADRs this creates
- Revisit if: the condition under which this decision should be reconsidered
```

## Rules

- Write one decision per ADR.
- Use `Accepted` only when the user has explicitly agreed. Otherwise use `Proposed`.
- Keep it short. An ADR records why a choice was made; it isn't a design document.
