# Implementation plan

Status: draft 2026-12-03, for review. Architecture: `docs/architecture.md`. Decisions: `docs/adr/`.
Sizes: **S** ≈ under a day, **M** ≈ 1–3 days, **L** ≈ 3–5 days of agent-assisted work, including tests. Sizes are for sequencing, not commitments.

**How the plan is executed:** slice by slice, following `docs/way-of-working.md`. Each slice gets a brief with a design sketch approved before code, and a PR merged by the user. Sizes below are for ordering work, not calendar time, because review gates add elapsed time.

## Overview

```mermaid
flowchart LR
  M2a["M2a Skeleton I<br/>login · workspaces · quick capture · CI"] --> M2b["M2b Skeleton II<br/>notes · editor · %todo links"]
  M2b --> M3a["M3a Server ops<br/>containers · EU host · backups · telemetry"]
  M2b --> M3b["M3b Desktop packaging<br/>macOS · Windows · Linux"]
  M2b --> F1["F1 Search + todo views"]
  F1 --> F2["F2 Editor workbench"] --> F3["F3 Tags · deadlines · command args"]
  F3 --> F4["F4 Lists + sublists"] --> F5["F5 Settings · global hotkey · export"]
  F5 --> F6["F6 Android"] --> F7["F7 Recurrence + reminders"]
  F7 --> F8["F8 Sharing"] --> F9["F9 E2EE"] --> F10["F10 Offline sync"]
```

M3a, M3b and F1 can run in parallel after M2b. F1 (search) is the user's first feature priority and doesn't depend on installers. GDPR export and erasure (3a.7) must be done before any external user is onboarded.

## Definition of done (every task and milestone)

1. **Builds and passes:** the code builds with nullable enabled and warnings treated as errors, and the analyzers pass.
2. **Tests:** unit and integration tests cover the new behaviour (architecture.md §10). Shared anchor vectors pass in C# and TypeScript where relevant.
3. **CI is green:** build, test, lint (`dotnet format --verify-no-changes`, eslint/tsc for `editor-web`), architecture tests and the licence gate.
4. **No content in logs:** the logging test passes for both server and client logs.
4b. **Authorization:** every new endpoint has a cross-user denial test (second seeded user → 404/403).
5. **Performance:** NFR-01 budgets hold for the affected paths. Server budgets run in CI; client budgets are run manually and recorded in the milestone notes.
6. **Documentation:** `architecture.md`, the domain model and ADRs are updated in the same change. New dependencies go through the license-auditor before merge.
7. **Milestone close:**
   - Demo on macOS. Client milestones also need Windows and Linux runs (OQ-18), either on CI runners or the user's machines. The in-web-view editor self-test runs on all three.
   - The license-auditor runs over the full dependency set.
   - `/checkpoint`.

---

## Phase 2: Walking skeleton

### M2a: Skeleton I (login, workspaces, quick capture, CI)

**Goal:** a desktop client logs in through real OIDC and manages workspaces and quick-capture todos through the real API. Everything is persisted with the sync and encryption foundations already in place.

| # | Task | Reqs / ADR | Size |
|---|---|---|---|
| 2a.0 | **Early cross-platform editor check:** run the existing spike's typing benchmark and self-test on **GitHub Actions Windows (WebView2) and Ubuntu (WebKitGTK 4.1 under `xvfb-run`) runners**. This happens *before* any production editor work, so a fallback to AvaloniaEdit costs nothing. A short manual feel check follows on real machines when available | ADR-0007, ADR-0019, NFR-01, OQ-18 | S |
| 2a.1 | **SDK and setup:**<br/>• target .NET 11; `global.json` pins SDK 11.0.100 with `latestFeature` (ADR-0022)<br/>• add `global.json`, `Directory.Build.props` (nullable, warnings as errors, analyzers) and central package management<br/>• create the `.slnx` with the layout in architecture.md §9<br/>• the desktop project gets an `app.manifest` declaring Windows 10/11 support (required by `NativeWebView` on Windows; found in the spike) | NFR-12 | S |
| 2a.2 | **CI (GitHub Actions):**<br/>• triggers: `pull_request` (required check on `main`) and `push` to `main` (ADR-0023)<br/>• build, test and lint on Linux, including `dotnet format --verify-no-changes` (catches the style rules the compiler build can't run, e.g. IDE0049 `string` vs `String` and IDE0003 `this.`)<br/>• a macOS + Windows client build job (same triggers)<br/>• a licence gate over NuGet and npm lockfiles that fails on non-permissive licences or maintenance-fee agreements and generates `THIRD-PARTY-NOTICES`<br/>• **split into slices:** 2a.2.1 workflow + first test project (xUnit v3 on Microsoft.Testing.Platform); 2a.2.2a licence gate with `nuget-license` over all projects, 2a.2.2b in-house licence tool + deny-list, 2a.2.2c third-party notices with bundled native components (ADR-0025, ADR-0026)<br/>• the other dependency audits (Testcontainers, ArchUnitNET, Avalonia Headless, eslint/typescript-eslint, base container images, the `OpenIddict.Client` tree, ADR-0011) move to the slices that add each package (process rule, docs/code-standards.md §12) | NFR-12, NFR-15, ADR-0018, ADR-0023, ADR-0025 | M |
| 2a.3 | **Server host** (split: 2a.3a no database: logging, correlation ID, health endpoints, OpenAPI, content-free test; 2a.3b: unit of work and the database check in `/health/ready`)**:**<br/>• minimal APIs and OpenAPI generation<br/>• JSON console logs with a correlation ID, `/health/live` and `/health/ready`<br/>• the content-free logging rules and their test<br/>• the unit of work (one connection and transaction per write request) | ADR-0016, ADR-0018, ADR-0027, NFR-07, NFR-13 | M |
| 2a.4 | **Module scaffolding:**<br/>• `Contracts` + implementation projects for `Identity`, `Workspaces`, `Todos`, `Notes` (empty) and `Changes`<br/>• one schema and migrations per module<br/>• the migration bundle run as a separate job<br/>• architecture tests | ADR-0016, ADR-0008 | M |
| 2a.5 | **Common entity base:**<br/>• UUIDv7 ids, `revision`, timestamps, tombstones, a content envelope per entity, reserved key columns<br/>• `Changes`: the per-user counter row (incremented under a row lock), `change_log` without content, `mutation_records`, `GET /changes?since=`<br/>• integration test: concurrent writers never let a reader skip a change<br/>• content envelope only on content-bearing entities; key-material tables are designed but not created (F9) | ADR-0012, NFR-09, NFR-11 | L |
| 2a.6 | **Write semantics:**<br/>• the mutation id is checked first, and the original response replayed<br/>• `base_revision` mismatch → 409; a create with an existing id → 409<br/>• idempotent `complete`/`uncomplete`<br/>• tests for each, including "lost response then retry"<br/>• **a second seeded user in the integration tests; cross-user denial tests** | ADR-0005, ADR-0011, NFR-10, FR-01 | M |
| 2a.7 | **Identity:**<br/>• ASP.NET Core Identity + OpenIddict (authorization code + PKCE, refresh tokens with rotation)<br/>• a seeded single account<br/>• `users` with an internal `UserId` separate from the IdP subject, a default workspace and a time zone<br/>• minimal login and consent pages<br/>• development certificates and a **persisted Data Protection key ring**, so restarts don't break logins<br/>• the seeded password exists in development only | ADR-0002, FR-01, FR-02 | L |
| 2a.8 | **Workspaces API:** create, rename, move (with a cycle check), tree, set default workspace. Access is checked through `ICurrentUser` | FR-10–FR-12 | M |
| 2a.9 | **Todos API (basic):** create in a workspace, complete and uncomplete, **delete (tombstone)**, list by workspace with completed todos hidden by default, keyset pagination | FR-20, FR-22, FR-75, NFR-01 | M |
| 2a.10 | **Desktop shell (Avalonia 12):**<br/>• login via `OpenIddict.Client.SystemIntegration` (system browser), tested on macOS, Windows and **Linux** (OQ-20)<br/>• `ITokenStore` behind thin OS wrappers or an audited library (OQ-19)<br/>• `settings.yaml` with the server URL and log level | ADR-0002, ADR-0006, FR-65 | L |
| 2a.11 | **Desktop features:**<br/>• workspace tree (create, rename, nest by drag or menu, set default)<br/>• quick-capture box on one shortcut, with a keyboard-searchable workspace picker<br/>• todo list per workspace with complete/uncomplete. Completing or deleting shows an **undo toast**, and a completed todo stays visible until the list refreshes<br/>• polling `/changes` to refresh | FR-10–13, FR-20, FR-26 | L |
| 2a.12 | **Local development:** `docker compose` (api + postgres + migrator) and a README for running the server and client locally | NFR-08 | S |

**M2a exit criteria:**
- Log in on macOS, then create, rename and nest workspaces and pick a default.
- Quick capture: press the shortcut, type the title, press Enter, with no other input. Then complete the todo. The change shows on a second running client within one poll interval.
- **Login works on Windows and Linux** too (closes OQ-20). The 2a.0 editor check passed or the fallback is decided.
- CI is green, including the licence gate and the architecture tests.

### M2b: Skeleton II (notes, editor, `%todo` links)

**Goal:** Markdown notes in the CodeMirror editor. `%todo` creates a linked todo, and the link works in both directions and survives edits, undo, cut/paste and conflicts.

| # | Task | Reqs / ADR | Size |
|---|---|---|---|
| 2b.1 | **Notes module:**<br/>• create, edit and delete notes in a workspace (content in the envelope)<br/>• `PUT /notes/{id}` carrying `anchors[]` and `newTodos[]`, executed in one unit of work (architecture.md §3.1)<br/>• `TodoSource` and `AnchorOccurrence` with the promotion and `source_removed` rules<br/>• a global unique anchor index; a collision returns **409 `anchor-collision` + `collidedAnchors[]`** (ADR-0020)<br/>• authorization: new todos only in the note's workspace; unreadable anchors are stored as references and never promoted; promotion only to notes the owner can read<br/>• `source_removed` → `linked` when an occurrence reappears<br/>• deleting a note keeps its todos (normal rules; the dialog comes in F2) | FR-30, FR-33, FR-35, ADR-0009, ADR-0016, ADR-0020 | L |
| 2b.2 | **`Notes.Syntax`:**<br/>• line-based parser, `ICommandHandler` registry, the `%todo <text>` handler<br/>• anchor grammar with shared test vectors (`tests/fixtures/anchor-grammar.json`) | FR-32, FR-38, ADR-0010 | M |
| 2b.3 | **`editor-web` (TypeScript):**<br/>• production version of the spike: anchor recognizer, status chips, Markdown highlighting<br/>• commit on leaving the line **and on blur, note close and app quit**; paired undo (with re-commit reusing the anchor); references for duplicates; `snapshot`, `replaceAnchor`, `setText` and `reveal` handling<br/>• `node:test` tests plus the shared vectors<br/>• the bundle is trimmed (only the Markdown grammar it needs) | FR-31 (highlighting), FR-34, ADR-0019 | L |
| 2b.4 | **Bridge and `Editor.CodeMirror`:**<br/>• versioned, validated message protocol (architecture.md §2.1)<br/>• `IEditorSurface` implementation<br/>• web view hardening: local page only, no navigation or new windows, CSP<br/>• focus messages | ADR-0019 | M |
| 2b.5 | **Saving (architecture.md §3.1b, ADR-0020):**<br/>• saves are built only from atomic `snapshot`s (content + full anchor set from one editor state)<br/>• one save in flight per note, with edits coalesced; retries resend the identical request<br/>• autosave about 1 s after typing stops, immediately after a commit, at least every 10 s while typing continues<br/>• a 409 with equal content counts as success; silent reload when `/changes` reports a newer revision and there are no unsaved edits<br/>• collision → regenerate anchors → resave<br/>• local draft: temp file, fsync, atomic rename on every snapshot; restored on start | NFR-10, NFR-14, ADR-0012, ADR-0020 | M |
| 2b.6 | **Conflict path (minimal, as ADR-0005 allows):**<br/>• a 409 on a note save (with unsaved edits) → load the server version into the note and save the local text as a **conflict copy** next to it, with a notice<br/>• `%todo` lines in the copy stay pending until merged<br/>• a side-by-side compare and merge view comes in F2 | ADR-0005, ADR-0009 | S |
| 2b.7 | **Navigation both ways:**<br/>• todo → note: open the note and reveal and highlight the anchored line<br/>• line → todo: the chip's menu shows the todo, and clicking toggles it<br/>• "source removed", "todo not shared" and "todo deleted" states | FR-33–FR-35 | M |
| 2b.8 | **Anchor lifecycle tests, split so CI runs them:**<br/>• **`node:test` on editor state:** commit, paired undo/redo, re-commit with the same anchor, duplicates as references, `replaceAnchor`, snapshot contents<br/>• **server integration tests:** occurrences, promotion in either save order, `source_removed` ↔ `linked`, collision 409, cross-user anchors never promoted, a lost response then retry, a conflict copy then merge<br/>• **in-web-view self-test** on all three OSs (CI under xvfb on Linux if stable, otherwise manual at milestone close)<br/>• the encryption-boundary rule is stubbed until encryption exists | ADR-0009, ADR-0020 | M |
| 2b.9 | **Production editor re-check on Windows and Linux:** the benchmarks, self-test and manual checklist on the production editor (2a.0 already de-risked the choice) | NFR-01, NFR-03, OQ-18 | S |
| 2b.10 | **Performance check:**<br/>• a 200 KB note: editor work < 16 ms p95 and cold start < 2 s<br/>• 50k seeded todos: lists < 200 ms | NFR-01 | S |

**M2b exit criteria:**
- Write a meeting note with three `%todo` lines, then open each todo from the todo list and land on its line, and toggle todos from their chips.
- Edit, cut and paste, and undo without losing links.
- Force a conflict and resolve it with no data loss.
- Kill the app mid-typing and restart with the draft restored.
- All of this on macOS, Windows and Linux.

---

## Phase 3: CI/CD and operations

### M3a: Server operations

| # | Task | Reqs / ADR | Size |
|---|---|---|---|
| 3a.1 | Container images (`api`, `migrator`) built and scanned in CI, pushed to a registry | NFR-08 | M |
| 3a.2 | **Choose the EU host and managed Postgres** (a decision with options → ADR). Infrastructure as code for one environment (staging) and then production. **Secrets store, rotation of the OpenIddict certificates, shared Data Protection key ring, and an admin CLI step to provision the first account** (no seeded passwords) | NFR-07, NFR-08, ADR-0002 | L |
| 3a.3 | Backups: ≤ 30-day retention, a **restore runbook tested with journal replay** (depends on 3a.7) | ADR-0014, NFR-07 | M |
| 3a.4 | OpenTelemetry traces and metrics, a central log backend, alerts (health, error rate, latency), dashboards. The license-auditor reviews all of it. **Note: Grafana and Loki are AGPL**, acceptable only unmodified and hosted by us (ADR-0001); include this in the options | NFR-13 | M |
| 3a.5 | Deployment pipeline: migrations as a pre-deploy job, rolling deploy, rollback procedure | NFR-08 | M |
| 3a.7 | **GDPR:**<br/>• data export (Markdown + JSON)<br/>• account erasure: hard-delete content, keep content-free tombstones, purge mutation records and client drafts<br/>• the DeletionJournal stored outside the backups<br/>• search index erasure is added in F1 | NFR-07, ADR-0014 | M |
| 3a.6 | Security basics: TLS, HSTS, rate limiting on auth endpoints, dependency vulnerability scanning in CI | — | S |

### M3b: Desktop packaging and distribution

| # | Task | Reqs / ADR | Size |
|---|---|---|---|
| 3b.1 | macOS: signed and notarized `.dmg` (needs an Apple Developer account) | NFR-03 | M |
| 3b.2 | Windows: signed installer that runs the Evergreen WebView2 bootstrapper (legal review of the WebView2 terms, OQ-22) | NFR-03, ADR-0019 | M |
| 3b.3 | Linux: Flatpak and/or `.deb`/`.rpm` depending on the system WebKitGTK 4.1. **No bundled WebKitGTK** | NFR-03, ADR-0019 | M |
| 3b.4 | Shipped `THIRD-PARTY-NOTICES` (from the licence gate), plus an About screen | NFR-06 | S |
| 3b.5 | Update mechanism: design and ADR (e.g. in-app update check vs store/Flatpak updates) | — | M |
| 3b.6 | Client crash and error reporting that respects the content-free rule (opt-in), or "none in v1" via ADR | NFR-07 | S |

**Phase 3 exit:** a fresh machine on each OS installs the signed app and logs in to the hosted EU staging environment. A restore drill is completed.

---

## Phase 4: Feature milestones (proposed order)

Order rationale: the user's own early priorities first (search in the first feature milestone; the editor workbench), then what unlocks the most value for professional use, then mobile, then the heavy "Later" items in dependency order (sharing → encryption → offline).

| # | Milestone | Requirements | Depends on / open questions |
|---|---|---|---|
| F1 | **Search and todo views:** full-text search (plain subtrees), desktop all-todos view, "show completed" filter, basic sort and filter. **An ADR first on how the Search index is fed** (via module contracts or a hook in the unit of work; respects tombstones, access and erasure) | FR-50, FR-72, FR-22, FR-51 | OQ-13 (views) |
| F2 | **Editor workbench:** tabs, split panes, note tree with drag-to-link, hidden Markdown markers, live styling, fenced code blocks, the "title differs" display, compare/merge view for conflicts, note and workspace delete/move with the FR-36 dialog, moving a linked todo **to another workspace**, Markdown export | FR-31, FR-34, FR-68–70, FR-74, FR-11, FR-21, FR-36, FR-37 (workspace part), FR-39 | OQ-24 (workspace delete rules) |
| F3 | **Tags, categories, deadlines, command arguments:** `#tag`, `#category:item`, `@workspace`, `due:`; unannotated / category / item views | FR-23, FR-38, FR-40–43 | OQ-10 (shared tags direction) |
| F4 | **Lists and sublists:** list todos, nested list editing, per-note todo view (`%todos` block / side panel), moving a linked todo under another parent todo | FR-24, FR-37 (parent part), FR-71, FR-73 | OQ-23 (indented `%todo` → child?) |
| F5 | **Settings, global hotkey, polish:** server-stored settings + YAML view, global quick-capture hotkey + tray, Vim mode (if wanted) | FR-27, FR-63, FR-65 | OQ-14 (Vim depth) |
| F6 | **Android:** cross-workspace todo view, quick capture (then the widget) | FR-28, FR-29, NFR-04 | OQ-15 (mobile spike) |
| F7 | **Recurrence and reminders** | FR-25, FR-60 | OQ-11, OQ-12 |
| F8 | **Multiple accounts and sharing** | FR-03, FR-14 | OQ-17 (shared erasure) |
| F9 | **Opt-in end-to-end encryption** | FR-61 | ADR-0003/0013; NSec mobile spike; OQ-22 legal |
| F10 | **Offline mode and sync** | FR-62 | ADR-0012 |

iOS follows F6 once Android is proven. A web client is out of scope (FR-64).

---

## Risks

| # | Risk | Likelihood / impact | Mitigation | Trigger to act |
|---|---|---|---|---|
| R1 | The CodeMirror web view underperforms or misbehaves on Linux (WebKitGTK) or Windows | Medium / High | Decisive test 2b.9; AvaloniaEdit fallback documented (ADR-0007/0019) | 2b.9 fails a threshold |
| R2 | The anchor and occurrence logic has edge cases that lose links | Medium / High | Lifecycle tests (2b.8), shared vectors, the server as arbiter, "source removed" never deletes | Any failing lifecycle test |
| R3 | OpenIddict depends on one primary maintainer | Low / Medium | Standard OIDC on the client; IdP swappable by configuration (ADR-0002) | No release for 12 months, or an unpatched CVE |
| R4 | Avalonia native Wayland stays in preview | Medium / Low | XWayland accepted (NFR-03) | User complaints about Linux blurriness |
| R5 | The unit of work couples modules and blocks extraction | Low / Medium | Limited to one documented use case; saga path known (ADR-0016) | Decision to extract a module |
| R6 | Scope creep from the editor wish-list delays the skeleton | Medium / Medium | All new editor features are Next (F2); the skeleton scope is fixed | A skeleton task grows beyond its size |
| R7 | Legal uncertainty: GDPR backups, WebView2 terms, LGPL if bundling | Medium / Medium | Avoid bundling; legal review before launch (OQ-22) | Before a commercial launch |
| R8 | Web view memory grows with many panes (~42 MB each) | Low / Low | Cap open panes; hidden tabs share one web view per pane | Memory > 1 GB in normal use |
| R9 | Retrofitting encryption later is harder than planned | Medium / High | Envelope, associated-data format, client-side parsing and reserved keys from day one; no server-side content features outside `ISearchService` | Any new feature that wants server-side content |
| R10 | 50k-todo views or the per-user change counter become a bottleneck | Low / Medium | Indexes, keyset pagination, performance seeds in CI | Budget breach in CI |
| R11 | A solo developer with an agent loses context between sessions | Medium / Medium | Docs as state (`STATUS.md`, ADRs, `/checkpoint` every session) | — |
| R12 | GitHub Actions macOS/Windows runner minutes cost money on a private repo | Medium / Low | Resolved: the repository is public, so standard runners are free (ADR-0024); CI runs only on PRs and `main` (ADR-0023) | Monthly cost noticeable |
| R13 | Lead time and cost of code signing (Apple Developer account, Windows certificate) | Medium / Medium | Start the paperwork at M2b; budget it | Not ready at M3b start |
| R14 | No regular access to Windows/Linux machines for the DoD runs | Medium / Medium | CI runners for automated checks (2a.0, 2b.8); a borrowed or virtual machine for feel checks | A milestone can't close |
| R15 | Avalonia 12 and NativeWebView 12.x are new; regressions possible | Medium / Medium | Pin versions; upgrade deliberately with the spike's benchmarks | A regression in an upgrade |
| R16 | The Flatpak runtime may not ship WebKitGTK 4.1; the Linux login callback needs a URL scheme registered via a `.desktop` file | Medium / Medium | Verify in 2a.10 (login) and 3b.3 (packaging); `.deb`/`.rpm` as an alternative | Either check fails |
| R17 | Lost or rotated server keys break logins or tokens | Low / High | Persisted Data Protection key ring and certificates in the secret store, rotation procedure (2a.7, 3a.2) | Any unplanned logout wave |
| R18 | .NET 11 is new: an early-release bug, or Avalonia (built for `net10.0`) misbehaving on .NET 11; support ends 14 Nov 2028 | Low / Medium | Spike passed on .NET 11 (ADR-0022); track patches; plan the upgrade to .NET 12+ in 2028 at the latest | Client issue only reproducible on .NET 11 |
