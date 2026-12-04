# 0023. GitHub Flow with merge commits; CI on pull requests and on main

- Status: Accepted
- Date: 2026-12-04
- Requirements: NFR-12
- Related: ADR-0018, docs/way-of-working.md

## Context
The repository had branch naming (`slice/<task>-<name>`) and "CI green before merge" in the way of working, but no overall branch model, merge method, protection rules or release approach. The plan said CI runs "on every push". There is one developer, one slice open at a time, and only the user pushes and merges. The server is SaaS that we deploy continuously; desktop clients ship as versioned releases (ADR-0001). Step commits inside a slice are reviewed and approved one by one, so they carry meaning. macOS and Windows runner minutes cost more than Linux on a private repo (plan risk R12).

## Options considered
### Branch model
- **A. GitHub Flow:** `main` always releasable; one short-lived branch per slice → PR → merge. Low ceremony and matches the slice workflow. Hotfixing an old client release needs a branch created at that point.
- **B. Git Flow:** long-lived `develop` + `main`, with `feature/*`, `release/*` and `hotfix/*` branches. Built for slow versioned release trains. Too heavy for one developer and a continuously deployed server.
- **C. Commit straight to `main`:** no branches or PRs. No CI gate before code lands, and no PR record of each slice.

### Merge method
- **Merge commit:** keeps the reviewed step commits, plus one merge commit per slice; `git log --first-parent main` lists the slices.
- **Squash:** one commit per slice; loses the reviewed step boundaries.
- **Rebase:** linear history with the step commits, but the slice boundaries disappear.

### CI triggers
- **`pull_request` + `push` to `main`:** the PR run is the merge gate, and GitHub tests the merge result (`refs/pull/N/merge`). The `main` run is a post-merge safety net and later the deploy trigger.
- **Only on merge to `main`:** cheapest, but reports breakage only after it is in `main`. No gate.
- **Every push to any branch:** duplicates the PR runs, because we never push without opening a PR.

## Decision
**GitHub Flow, merged with merge commits, with CI on `pull_request` and on `push` to `main`.** Main reason: it is the lightest model that still gates every change into `main` with green CI, and it keeps the step history the user reviewed.

- **Branches:** `slice/<task>-<short-name>` for slice work. Other short-lived work uses `docs/<name>` or `fix/<name>`. Every branch goes through a PR.
- **No branch protection on `main`:** nobody pushes directly to `main`, by agreement. Claude can't push at all: `.claude/settings.json` denies `git push`. For a single developer, an agreed rule is enough.
- **CI jobs:** the Linux build, test, lint and licence gate run on every PR run and every `main` run. The macOS and Windows client builds also run on both; this is free because the repository is public (ADR-0024).
- **Releases:** a client release is a tag `vX.Y.Z` on `main`. A `release/x.y` branch is created from a tag only when a shipped client needs a hotfix after `main` has moved on. Design now, build in phase 3.

## Consequences
- Positive:
  - by agreement, nothing reaches `main` without green CI
  - the PR history records each slice
  - `main` is always deployable, which suits continuous server delivery
- Negative / accepted trade-offs:
  - the history is non-linear because of the merge commits
  - "green CI before merge" and "no direct pushes to `main`" are discipline, not enforced by GitHub; a mistaken push to `main` is caught by the `main` CI run afterwards
  - work-in-progress pushes without a PR get no CI, which is acceptable because we always push together with a PR
  - for a slice to merge cleanly, its branch must be rebased or updated onto `main` first; one slice open at a time keeps this rare
- Follow-ups:
  - 2a.2: workflow triggers as above
  - phase 3: the release tagging and hotfix procedure
- Revisit if: several people work in parallel (then add branch protection), clients need long-term support for several versions, or the repository is split.
