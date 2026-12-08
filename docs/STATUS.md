# Status (updated 2026-12-08)

## Phase and step
**Phase 2 (walking skeleton).** 2a.1 and 2a.2.1 merged (PRs #1, #2). **Slice 2a.2.2a (licence gate)** built on `slice/2a.2.2-licence-gate`, uncommitted, awaiting the user's review.

## Done since 2026-12-07
- 2a.2.1 merged: CI runs on PRs and `main`; all three OS jobs green on the first run.
- Licence-gate research (`docs/research/licence-gate.md`), verified by a scratchpad trial of `nuget-license` 4.0.19 on our repo.
- ADR-0025: `nuget-license` gate over all projects with a minimal allow-list; reviewed per-version overrides; in-house notices tool (2a.2.2b); notices as a CI artifact; npm decided in 2b.3.

## Slice 2a.2.2a (uncommitted)
- `dotnet-tools.json` (the .NET 11 SDK puts it at the repo root, not `.config/`), `licences/allowed-licences.json`, `licences/overrides.json` (ANGLE: BSD-3-Clause, ANGLE authors' copyright).
- CI: "Restore .NET tools" + "Licence gate" steps after restore in the Linux job.
- Verified locally: 65 packages pass (exit 0); without BSD-3-Clause allowed, ANGLE fails even with its override (exit 1).

## Next steps (in order)
1. The user reviews 2a.2.2a, gives commit permission, pushes, opens the PR, merges.
2. Slice 2a.2.2b: in-house notices tool (deny-list, committed licence texts, native-library supplements), notices as CI artifact.
3. Then 2a.3 (server host).

## Notes for the next session
- The user is an experienced engineer but **new to C# and .NET**: explain .NET concepts when they first appear; the user likes to write small pieces (e.g. tests) with line-by-line guidance.
- The user wants to be heavily involved: one choice at a time (AskUserQuestion), test each step in the scratchpad first, never commit without permission.

## Blocked on / waiting for the user
- Review of and commit permission for 2a.2.2a.
