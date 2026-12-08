# Status (updated 2026-12-08)

## Phase and step
**Phase 2 (walking skeleton).** 2a.1 … 2a.2.2b merged (PRs #1–#4). **Slice 2a.2.2c (third-party notices)** built on `slice/2a.2.2c-notices`, uncommitted, awaiting the user's review. It completes task 2a.2.

## Slice 2a.2.2c (uncommitted)
- `notices` command: reads the shipped-package report (Desktop, 25 packages), `licences/bundled-components.json` (21 audited native components) and `licences/texts/` (SPDX + 2 custom); fails on a missing text, copyright or out-of-date component audit; else writes a deterministic THIRD-PARTY-NOTICES.
- `Program.cs` is now a dispatcher; commands in `Commands/`. 22 tests (12 new, red first).
- CI: shipped report, notices, upload as the `licences` artifact (actions/upload-artifact v7.0.2 by SHA, 30 days).
- ADR-0026 resolves OQ-25 (native components = reviewed entries; texts once per licence; SPDX texts).
- Tmds.DBus.Protocol copyright lines added to `licences/overrides.json`.

## Next steps (in order)
1. The user reviews 2a.2.2c, commits, pushes, PR, merge. Download the `licences` artifact once and read the notices.
2. 2a.3 (server host).

## Notes for the next session
- The user is an experienced engineer but **new to C# and .NET**: explain .NET concepts when they first appear; the user likes to write small pieces (e.g. tests) with line-by-line guidance.
- The user wants to be heavily involved: one choice at a time (AskUserQuestion), test each step in the scratchpad first, never commit without permission.

## Blocked on / waiting for the user
- Review of and commit permission for 2a.2.2c.
