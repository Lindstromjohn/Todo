# Status (updated 2026-12-03)

## Phase and step
**Phase 2 (walking skeleton) has started.** The plan was approved on 2026-12-03. No application code exists yet. The next step is the first slice brief.

## Done this session
- Editor spike and decision: CodeMirror 6 (ADR-0019). Report: `docs/research/editor-spike.md`.
- Brief step 5:
  - `docs/architecture.md` (single source of truth) and `docs/implementation-plan.md` (M2a, M2b, M3a, M3b, F1–F10, definition of done, 17 risks)
  - the architecture review of the full document set: 1 blocker and 9 majors fixed
- ADR-0020 (note save and anchor protocol) accepted. It supersedes ADR-0009's collision clause.
- Requirements: FR-75 (delete a todo, with undo). FR-37 split between F2 and F4. NFR-07 scope (GDPR export and erasure in M3a).
- Way of working v2 (`docs/way-of-working.md`, summarized in CLAUDE.md):
  - slices of ~300–400 lines
  - a brief with a design sketch approved before code
  - uncommitted changes reviewed locally in VS Code
  - commits only with per-task permission
  - no remote changes without an explicit instruction
- CLAUDE.md switched to phase 2.

## Next steps (in order)
1. Optional: set up the developer workspace (VS Code + the Claude Code extension). Optionally enforce the git rules with Claude Code permission rules (needs the user's OK).
2. **Slice brief for 2a.0:** the early cross-platform editor check on GitHub Actions Windows/Linux runners. It needs permission to push a branch, because CI runs on GitHub.
3. Slice briefs for 2a.1 (SDK and solution setup) and 2a.2 (CI), one at a time, each with a design sketch.

## Blocked on / waiting for the user
- Permission to commit this session's documentation changes.
- Choice of the first slice (2a.0 needs a push to run on GitHub runners; 2a.1 can be done fully locally).
