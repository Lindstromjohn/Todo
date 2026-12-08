# Status (updated 2026-12-07)

## Phase and step
**Phase 2 (walking skeleton).** 2a.1 merged (PR #1). **Slice 2a.2.1 (CI workflow + first test project)** built on `slice/2a.2-ci`, uncommitted, awaiting the user's review.

## Done since 2026-12-04
- Branch strategy and CI triggers (ADR-0023): GitHub Flow, merge commits, CI on PRs into `main` and pushes to `main`; no branch protection, by agreement. Trunk-based development may replace it later.
- Repository public, all rights reserved (ADR-0024, `LICENSE`). History rewritten to the no-reply email; new repo `Lindstromjohn/Todo`; old repo deleted; local traces removed; `includeIf` in `~/.gitconfig` sets the no-reply email for everything under `~/todonotes/`.
- 2a.2 split: 2a.2.1 (workflow + test project), 2a.2.2 (licence gate + notices). Other audits move to the slices that add each package.

## Slice 2a.2.1 (uncommitted)
- `.github/workflows/ci.yml`; actions pinned by SHA (checkout v7.0.1, setup-dotnet v6.1.0); telemetry off.
- `tests/TodoApp.Server.Host.Tests` with `GetRoot_ReturnsOkWithServerName` (written by the user).
- xUnit v3 4.0.4 on Microsoft.Testing.Platform (`global.json`), `Microsoft.AspNetCore.Mvc.Testing` 11.0.0; audited 2026-12-07.
- `.editorconfig`: CA1707 off under `tests/` (test naming convention).
- Verified locally with the CI command sequence; the workflow itself runs on the first PR.

## Next steps (in order)
1. The user reviews 2a.2.1, gives commit permission, pushes and opens the PR; the first CI run is the workflow's test.
2. Slice 2a.2.2: licence gate + `THIRD-PARTY-NOTICES` (tool research first).
3. Then 2a.3 (server host).

## Notes for the next session
- The user is an experienced engineer but **new to C# and .NET**: explain .NET concepts when they first appear; the user likes to write small pieces (e.g. tests) with line-by-line guidance.
- The user wants to be heavily involved: one choice at a time (AskUserQuestion), test each step in the scratchpad first, never commit without permission.

## Blocked on / waiting for the user
- Review of and commit permission for 2a.2.1.
