# Status (updated 2026-12-08)

## Phase and step
**Phase 2 (walking skeleton).** 2a.1, 2a.2.1, 2a.2.2a merged (PRs #1–#3). **Slice 2a.2.2b (licence tool + deny-list check)** built on `slice/2a.2.2b-licence-tool`, uncommitted, awaiting the user's review.

## Slice 2a.2.2b (uncommitted)
- `tools/TodoApp.Tools.Licences` (console app, CI only) + `tests/TodoApp.Tools.Licences.Tests` (10 tests, written red first).
- `check-denied` reads the nuget-license JSON report and `licences/denied-packages.json` (NuGet version ranges via NuGet.Versioning 8.0.0, audited); exit 0 / 1 violations / 2 bad input.
- Deny-list: FluentAssertions [8.0.0, ), Avalonia.Controls.WebView [11.3.11, 11.3.16], JsonSchema.Net and Devlooped.CredentialManager all versions (first fee version unknown).
- CI: "Licence report" + "Deny-list check" after the build. `artifacts/` ignored.
- Native-component audit (for 2a.2.2c) running/done: see docs/dependencies.md.

## Next steps (in order)
1. The user reviews 2a.2.2b, commits, pushes, PR, merge.
2. Slice 2a.2.2c: notices composer, licence texts, bundled native components, upload as CI artifact (needs actions/upload-artifact audit).
3. Then 2a.3 (server host).

## Notes for the next session
- The user is an experienced engineer but **new to C# and .NET**: explain .NET concepts when they first appear; the user likes to write small pieces (e.g. tests) with line-by-line guidance.
- The user wants to be heavily involved: one choice at a time (AskUserQuestion), test each step in the scratchpad first, never commit without permission.

## Blocked on / waiting for the user
- Review of and commit permission for 2a.2.2b.
