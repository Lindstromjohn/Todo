# 0024. Make the repository public, with all rights reserved

- Status: Accepted
- Date: 2026-12-04
- Requirements: NFR-12
- Related: ADR-0001, ADR-0023, plan risk R12

## Context
CI runs on GitHub Actions (ADR-0023). The user is on GitHub Free. On private repos, the Free plan has a monthly Actions allowance, and macOS and Windows runners use it up much faster than Linux. Standard hosted runners are free on public repositories ([GitHub Actions billing](https://docs.github.com/en/billing/concepts/product-billing/github-actions)). ADR-0001 makes the server hosted SaaS only, with only the clients distributed. A scan of all 12 commits before publishing found no secrets. The only personal data was the author email, which was rewritten to the user's GitHub no-reply address. Publishing can't be undone in practice: clones, forks and archives keep copies.

## Options considered
### Option A: stay private
- Pro: code, docs, roadmap and security design stay confidential.
- Con: CI must fit the Free allowance, so the macOS and Windows client builds run only on `main`, plus manual runs.
### Option B: make it public
- Pro: standard-runner CI is free on all OSs, so every PR can run the full matrix.
- Con: the server code (ADR-0001's moat), the docs, the roadmap and the security design are readable by anyone, permanently.
### Option C: stay private and buy a paid plan
- Pro: a larger allowance, and branch protection becomes available.
- Con: a recurring cost for a single developer.

## Decision
**Make the repository public, with a `LICENSE` stating "all rights reserved".** This is the user's choice: free CI on all OSs outweighs keeping the source confidential. The `LICENSE` file makes it explicit that the repo is source-available for reading, not open source.

## Consequences
- Positive:
  - the macOS and Windows jobs can run on every PR without cost (R12 is resolved)
  - the history uses the no-reply email from now on (repo-local `user.email`)
- Negative / accepted trade-offs:
  - competitors can read the server code and all design documents
  - "all rights reserved" is a legal position, not a technical barrier, so it is costly to enforce
  - GitHub's Terms of Service let other GitHub users view and fork public repos on GitHub
- Rules from now on:
  - never commit secrets, real user data, customer names, or personal or employer data; development secrets live outside the repo (user secrets or environment variables)
  - the licensing rule in CLAUDE.md is unchanged: the clients are still distributed closed source and commercially, because "public" is not "open source"
- Follow-ups:
  - the user force-pushes the rewritten `main`, then switches the repo to public
  - 2a.2 adds secret scanning to CI, or enables GitHub's free secret scanning for public repos
- Revisit if: the business model changes (e.g. an open-core or source-available licence), or the exposure of the source causes a concrete problem; making the repo private again hides it from then on, but not the copies already taken.
