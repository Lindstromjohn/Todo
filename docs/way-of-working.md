# Way of working

Version 2, agreed 2026-12-03. **Not set in stone:** we revise it together at milestone retros or whenever either of us notices friction. Record every change in the changelog at the bottom.

## Goal
We build the product gradually and together. The user, an experienced software engineer, must stay in touch with the codebase well enough to reason about every decision. **Claude is responsible for making sure that doesn't erode**, and must never run off and implement large changes without the user's oversight.

## The loop (one slice at a time)

```mermaid
flowchart LR
  A[Pick next slice<br/>from the plan] --> B[Slice brief<br/>+ design sketch]
  B -->|user approves / adjusts| C[Implement on a local branch<br/>left UNCOMMITTED]
  C --> R[Guided tour<br/>user reviews locally in IDE]
  R -->|changes requested| C
  R -->|user: 'commit'| K[Commit locally]
  K -->|user: 'push / open PR'| D[Push + PR<br/>CI runs]
  D -->|user merges, or instructs Claude to| E[Update codebase map<br/>+ STATUS]
  E --> A
  B -.->|rejected| B
```

1. **Slices:** one concern, about **300–400 changed lines including tests**. A plan task (e.g. 2a.5) usually becomes several slices.
2. **Slice brief with design sketch:** posted *before any code* and approved by the user (template below). No approved brief, no code.
3. **Implementation:** on a local branch named `slice/<task>-<short-name>`. Only what the brief covers. **Changes stay uncommitted.**
4. **Local review:** Claude posts the guided tour (template below) in the chat. The user reviews the uncommitted diff in their IDE (see "Tooling") and asks questions or requests changes.
5. **Commit:** **only when the user explicitly says so, for that specific slice.** Permission for one slice doesn't carry over to the next.
6. **Remote:** **push, opening a PR, merging, deleting branches, tags, releases, or anything else that changes the GitHub repository happen only on the user's explicit instruction.** When asked to open a PR, the guided tour becomes its description. CI must be green before merge. Slices are merged with a **merge commit** (ADR-0023).
7. **After merge:** update `docs/codebase-map.md` if the structure changed, and `docs/STATUS.md`. Then propose the next slice. **Only one slice is open at a time.**

## Branches and CI (ADR-0023)
- **GitHub Flow:** `main` is always releasable. Nobody pushes directly to `main`; this is agreed, not enforced by branch protection.
- **Short-lived branches:** `slice/<task>-<short-name>` for slices; `docs/<name>` or `fix/<name>` for other work. Every branch reaches `main` through a PR.
- **Merge method:** merge commit, so the reviewed step commits stay and `git log --first-parent main` lists the slices.
- **CI runs on** `pull_request` (the merge gate) and on `push` to `main` (safety net, later deploys). There are no CI runs on branch pushes without a PR.
- **Releases (phase 3):** a tag `vX.Y.Z` on `main`. A `release/x.y` branch is cut from the tag only for a hotfix to a shipped client.

## Git rules (hard)
- Never commit without explicit permission for that task.
- Never push, merge, open or close PRs, or change anything on the remote without an explicit instruction.
- Never rewrite history that the user has seen (no amend or rebase of reviewed commits) without asking.
- Documentation changes follow the same rule: proposed, reviewed, then committed on permission.

## Tooling (recommended)
- **Workspace:** open the repository folder in **VS Code**, and run Claude Code in VS Code, either through the **Claude Code VS Code extension** or the CLI in VS Code's integrated terminal, connected with `/ide`. Claude then sees the user's open file and selection, and proposed edits appear in VS Code's diff view.
- **Reviewing a slice:** VS Code's **Source Control** view lists every uncommitted file. Clicking one shows a side-by-side diff. The PR tour gives the reading order. Questions can be asked in the Claude panel about a selected piece of code.
- **C# support:** the C# Dev Kit extension in VS Code. JetBrains Rider is a strong alternative for C#, and Claude Code has a JetBrains plugin too. These are local developer tools, not product dependencies.
- **Learning mode (since 2026-12-04):** the user has the `learning-output-style` plugin installed. At meaningful decision points in a slice (a key rule, a method body of 5–10 lines), Claude asks the user to write that piece instead of writing it, then reviews it. This is part of staying in touch with the code.
- **Enforcement (in place since 2026-12-03):** Claude Code permission rules in `.claude/settings.json` *ask the user* before `git commit`, merge, rebase, reset, tag, branch deletion, `git -C …` and `gh api`, and *deny* `git push` and PR/release/repo/workflow commands via `gh`. Pushes are done by the user (`! git push` or VS Code's Sync). Prefix rules can't catch every form of a command, so the written rules above still apply.

## Stop rules: Claude stops and asks instead of continuing when
- the work grows beyond the approved brief (in scope or in size)
- the design sketch turns out not to work and the structure would change
- a deviation from an ADR or `docs/architecture.md` would be needed
- a new dependency would be added (it also needs the license-auditor)
- code outside the slice's scope would need to change
- a test fails for a reason Claude doesn't understand
- a choice comes up that the user would reasonably want to make

**No hidden parallel work:** no subagents writing code, and no bulk or automated refactors, without the user's explicit go-ahead for that specific case. Research and review agents may run as before.

## Staying in touch (light-touch checks)
- **Every slice:** the guided tour before commit, with a "decisions I made while coding" list.
- **At each milestone close:** Claude lists the code areas the user hasn't reviewed or touched recently and offers a short guided tour of each. Then a retro on this document.
- **Codebase map:** `docs/codebase-map.md` (created with the first code slice) gives entry points, where each module lives, how a request flows and where tests live. It is kept current in every PR that changes the structure.

## Template: slice brief

```markdown
## Slice <task>.<n>: <title>
**Goal:** one or two sentences. **Requirements/ADRs:** FR-xx, ADR-nnnn. **Estimated size:** ~N lines.

### Design sketch
- **Files:** tree of files added or changed, one line each on its purpose
- **Types:** each class/record/interface with its single responsibility, and which project/module owns it
- **Members:** public members with signatures; which logic is an instance member,
  which is a static/free function (and why), and what is private
- **Data flow:** the call path from entry point to persistence (a short list or Mermaid)
- **Error handling:** what can fail and how it surfaces

### Tests
The test list (unit, integration, architecture) with one line each.

### Choices for you
Options that I'd otherwise decide silently, each with my default.

### Out of scope
What this slice deliberately doesn't do.
```

## Template: PR guided tour

```markdown
## Intention  (what problem the slice solves and what the outcome is; links to the brief and requirements)
## Data formats first  (only when needed to follow the code: an example of each JSON/YAML file or message involved)
## Walkthrough  (start at the logical entry point of what this slice built and follow the execution path step by step:
##              quote each piece of code where it runs, state its intention unless the code makes it obvious,
##              explain new C#/.NET constructs where they appear, show example JSON/YAML wherever data is read or written;
##              end with how the tests exercise the same path)
## Decisions I made while coding  (anything not in the brief, with a reason)
## Deviations from the brief  (none / list)
## Unsure about  (where I'd like your eyes)
## Left out on purpose
## How to try it  (commands)
```

## Changelog
- 2026-12-04, v2.2: learning mode (the user writes key pieces at decision points).
- 2026-12-03, v2.1: git rules enforced by Claude Code permission rules.
- 2026-12-08, v4: guided tours are execution walkthroughs: intention, data formats when needed, then from the logical entry point step by step with the intention of each piece and example JSON/YAML.
- 2026-12-04, v3: branch model, merge method and CI triggers (ADR-0023).
- 2026-12-03, v2: changes are reviewed **locally in the IDE before any commit**; commits only with per-task permission; no remote changes (push, PR, merge) without explicit instruction; tooling section (VS Code + Claude Code extension).
- 2026-12-03, v1: the initial agreement. The user approves a design sketch before each piece of implementation (file structure, what goes where, member vs non-member functions). Slices of ~300–400 lines. Review in GitHub PRs, merged by the user. Light-touch checks at milestone close.
