---
name: checkpoint
description: Wrap up a work session so the next session can continue from the documents alone. Use when the user says "checkpoint", "wrap up", "let's stop here", or before switching to a new session or phase.
---

# Session checkpoint

The documents, not the chat, hold the project state. A fresh session with no chat history must be able to continue from them.

## Steps

1. **Capture decisions:** for every decision the user made this session that has no ADR yet, record one using the `adr` skill.
2. **Capture answers:** fold the user's answers to questions into the right documents (requirements, domain model, architecture). Answers left only in the chat are lost.
3. **Update open questions:** in `docs/open-questions.md`, remove the resolved items and add new ones, in priority order, each with a note on who or what can resolve it.
4. **Check consistency:** quickly scan for contradictions between `CLAUDE.md`, `docs/brief.md`, the ADRs and the other documents. Fix them, or list them as open questions.
5. **Update `docs/STATUS.md`** (create it if missing). Replace its contents with:

```markdown
# Status (updated YYYY-MM-DD)
## Phase and step
e.g. Phase 1 (plan), brief step 4: options presented, awaiting decisions.
## Done this session
## Next steps (in order)
## Blocked on / waiting for the user
```

6. **Phase change:** if the phase changed, update the "Current phase" section of `CLAUDE.md`.
7. **Commit:** propose a commit message summarizing the session (e.g. `docs: decide note storage (ADR-0003), update plan`). Commit only if the user agrees.
8. **Report:** reply with the contents of STATUS.md and the files you changed.
