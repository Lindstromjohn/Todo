# Status (updated 2026-12-04)

## Phase and step
**Phase 2 (walking skeleton), task 2a.1 (SDK and setup), steps 1–4 committed, step 5 built and awaiting the user's review (uncommitted).** Working on the local branch `slice/2a.1-sdk-setup` (not pushed). The user decides each choice step by step and reviews each file before the next step (agreed way of working for 2a.1).

## Done (2026-12-03 – 2026-12-04)
- Cross-platform editor checks (OQ-18): Windows approved on a real laptop (needs an `app.manifest`); Linux checked in a Docker container (`spikes/editor/linux/`), thresholds pass; drag and drop must be accepted by the Avalonia shell (architecture.md §2 updated). Report: `docs/research/editor-spike.md`.
- Code standards agreed (`docs/code-standards.md`, ADR-0021), plus: highly structured, readable over concise, deliberate reuse (ask the user when unsure), red/green TDD for logic-heavy code, root cause before fix.
- **.NET 11** chosen (ADR-0022; .NET 10 and 11 both supported to 14 Nov 2028). Spike re-run on net11.0 passes.
- Git rules enforced by `.claude/settings.json` (commit etc. ask; push/PR denied). Learning mode plugin installed (active from the next session).
- Root name for projects and namespaces: **`TodoApp`** (product called "todo" for now; avoids clashing with the class `Todo`).
- 2a.1 steps, committed locally:
  1. `global.json`: SDK 11.0.100, `latestFeature`, no previews (844ee8e)
  2. `Directory.Build.props`: net11.0, nullable, implicit usings, warnings as errors always, analyzers Recommended, style in build, XML docs only in `*.Contracts` (fcb319e)
  3. `Directory.Packages.props`: central versions, transitive pinning, lock files (locked on CI), vulnerability audit; packages added by the slices that use them (fcb319e)
  4. `.editorconfig` + `.gitattributes`: standards = build errors, taste = suggestions, LF everywhere; `spikes/` opts out of all of it (fcb319e)

## Step 5 (uncommitted, awaiting review)
- Choices: `.slnx` solution; create only `TodoApp.Server.Host` and `TodoApp.Desktop` now (later projects come with their slices); full `TodoApp.` prefix (folder = project = assembly = namespace); `.gitignore` extended by hand; Avalonia views in XAML (`.axaml`).
- `Avalonia.Desktop` and `Avalonia.Themes.Fluent` 12.2.1 audited: pass (new notice duties: ANGLE BSD-style, Tmds.DBus.Protocol MIT). `docs/dependencies.md` updated.
- Docs: architecture.md §9 names, implementation-plan 2a.1 (`.slnx`), new `docs/codebase-map.md`.
- Verified: solution and spike build with 0 warnings; `dotnet format --verify-no-changes` passes; host answers `GET /`; desktop starts without errors.

## Next steps (in order)
1. The user reviews step 5 locally and gives permission to commit.
2. Then 2a.2 (CI on GitHub Actions); it needs the user's first push. Propose CI path filters (docs-only changes skip the build).

## Notes for the next session
- The user is an experienced engineer but **new to C# and .NET**: explain .NET concepts when they first appear.
- The user wants to be heavily involved: one choice at a time (AskUserQuestion), explain what each file is for, test each step on throwaway projects in the scratchpad, never commit without permission.

## Blocked on / waiting for the user
- Review of and commit permission for 2a.1 step 5.
