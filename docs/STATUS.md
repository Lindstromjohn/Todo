# Status (updated 2026-12-04)

## Phase and step
**Phase 2 (walking skeleton), task 2a.1 (SDK and setup), steps 1–4 of 5 done.** Working on the local branch `slice/2a.1-sdk-setup` (not pushed). The user decides each choice step by step and reviews each file before the next step (agreed way of working for 2a.1).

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

## Next steps (in order)
1. **The user starts a new Claude Code session** (activates learning mode) and installs C# Dev Kit in VS Code; optionally the `csharp-lsp` + `microsoft-docs` plugins and `dotnet tool install --global csharp-ls`.
2. **2a.1 step 5: solution and projects.** Explain, then ask the user one choice at a time:
   - `.slnx` (new format) vs `.sln`
   - which projects to create now vs when slices need them
   - remaining project names under `TodoApp` (e.g. what `Notes.Syntax` in architecture.md §9 becomes)
   - root `.gitignore` for .NET (`dotnet new gitignore`), required before the first build
   - the desktop project gets the Windows `app.manifest` (if created now)
   - create `docs/codebase-map.md` (first code slice); update architecture.md §9 names
   - rebuild **everything** incl. the spike and run `dotnet format --verify-no-changes` before hand-over
3. Then 2a.2 (CI on GitHub Actions); it needs the user's first push.

## Notes for the next session
- The user is an experienced engineer but **new to C# and .NET**: explain .NET concepts when they first appear.
- The user wants to be heavily involved: one choice at a time (AskUserQuestion), explain what each file is for, test each step on throwaway projects in the scratchpad, never commit without permission.

## Blocked on / waiting for the user
- Nothing blocking. Step 5 starts in the new session.
