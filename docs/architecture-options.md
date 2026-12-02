# Architecture options

Status: **Decided 2026-12-02** (revision 2 after the architecture review; see "Review log" at the end). Decisions are recorded in ADR-0006–0018. D13 remains a direction only (OQ-10). D8's shared-workspace erasure is deferred (OQ-17). Q-A: no note history in v1. Q-B: no object-storage abstraction until attachments. Q-C: Avalonia's build-time telemetry is acceptable. This file is kept as the record of options; `docs/architecture.md` (step 5) becomes the source of truth.
Inputs: `docs/brief.md`, `docs/requirements.md`, `docs/domain-model.md`, ADR-0001–0005, `docs/research/*`.
Licences named here are as reported by research. `docs/dependencies.md` (license-auditor) is authoritative.

Scope labels: **Now** = walking skeleton. **Next** = phase 3 or an early feature milestone. **Later** = design for now, build later. **Out** = out of scope for now.

---

## Part A. Challenges (brief step 3)

| # | Idea in the brief | Challenge | Proposal |
|---|---|---|---|
| C1 | "Most things configurable through YAML" | Configurability with no concrete requirement costs code, validation, docs and tests. YAML is unusable on mobile. | Make configurable only what a requirement names. Settings are stored per user on the server, with YAML as a power-user view (D9). |
| C2 | Note storage abstraction (fileshare / local directory), plus "keep an object-storage abstraction for later" (6.4) | Notes are in the database (CLAUDE.md). An abstraction with no implementation behind it is speculative. | Drop it now. Add a blob-storage interface when attachments arrive (Later). **The user confirms (Q-B).** |
| C3 | Separate apps per OS "acceptable" | Three apps would triple the work. | One Avalonia desktop app. Native code only for widgets, plus a thin JS layer if the editor is web-based (D2). |
| C4 | "Each module extractable into a service" | Fine as a discipline. A message bus or outbox now has no requirement behind it. | Use in-process interfaces. The one cross-module transaction is designed explicitly (D10). |
| C5 | Quick capture and `%todo` as separate features | Two syntaxes to learn. | Quick capture uses the same grammar (`buy milk #home @personal due:fri`). One parser. Unresolved `@`/`#` stays plain text, and `\@` escapes (D5). |
| C6 | "Unannotated" view plus a default workspace | Together these form an inbox, split over two concepts. | Keep as specified. Consider presenting the default workspace as an **Inbox** (Next). No change to the model. |
| C7 | Opt-in per-subtree encryption (ADR-0003, decided) | Two modes for content-dependent features means more testing. | Only the FR-50 search interface is abstracted now. Export and reminder-text variants are designed when they are built. |
| C8 | No note version history in the brief | Conflict copies exist (ADR-0005), but there is no way back to an older version of a meeting note. | **Question Q-A.** |
| C9 | v1 is online-only | A network drop followed by an app crash loses everything typed since the last save, which contradicts ADR-0005's "never lose meeting notes". | **Now:** unsaved note buffers are written to a local draft file and restored on start. This is not offline mode (R9). |

---

## Part B. Known tensions (brief §6)

| § | Tension | Position |
|---|---|---|
| 6.1 | Linking | ADR-0004 sets the semantics. The mechanism is an anchor token plus server-side **occurrence tracking** (**D4**). |
| 6.2 | Where parsing runs | On the client from day one: a C# parser, plus a tiny JS anchor recognizer if CodeMirror is chosen (D2, D5). Search runs on the server for plain subtrees and in a client index for encrypted ones (FR-50). Key sharing: **D8**. |
| 6.3 | Two hierarchies | Two trees with clear rules (**D11**). |
| 6.4 | Note storage | **Agree: notes go in the database**, in the entity's payload envelope. Notes and todo links can be saved together (D4/D10), backup and erasure are simpler, and an encrypted note is just a blob. Postgres stores 200 KB values out of line automatically (TOAST). Object-storage abstraction: see C2 / Q-B. |
| 6.5 | Skeleton scope | Right content, but large for one slice. Split it into **M2a** (OIDC login, workspaces, quick capture, change log, CI, health/logs) and **M2b** (notes, editor, `%todo`, anchors, links in both directions, conflict path, local drafts). Nothing to cut. |
| 6.6 | Ops basics | Minimal set now (**D12**). |
| 6.7 | YAML | **D9**, C1. |
| 6.8 | Shared categories | **D13** (direction only). |
| 6.9 | Recurrence | Direction only (OQ-11): support "every" (fixed schedule) and "after" (relative to completion). A series holds **one open occurrence**, and occurrence ids are derived deterministically from series id + index, so two offline devices can't create duplicates. Completed occurrences are the history. A recurring list copies its child structure, reset, into the next occurrence. A `%todo` line links to the series. |
| 6.10 | Over-engineering | See the over-engineering check near the end of this file. |

---

## Part C. Decisions

### D1. Client UI framework (FR-26, FR-30, NFR-01, NFR-03, NFR-04, NFR-05)

| | A. Avalonia 12 | B. Uno Platform 7 | C. Avalonia on desktop + MAUI on mobile |
|---|---|---|---|
| Platforms | Windows, macOS, Linux (X11; Wayland new), Android, iOS, WASM | Same set; Wayland unconfirmed; Mac Catalyst dropped | Desktop: Avalonia. Mobile: MAUI |
| Licence | MIT core | Apache-2.0 | MIT + MIT |
| Linux maturity | Strongest of the three (own Skia renderer, long X11 track record) | Weaker evidence | Avalonia |
| API stability | Stable major versions | More churn between majors | Two stacks |
| Risk | Wayland status; WebKitGTK needed if a webview is used | Churn, Wayland | Double UI investment |

**Recommendation: A.** Both A and B are free and cover every platform. A wins on Linux maturity and API stability (R17).

### D2. Editor component and Vim path (FR-31, FR-33, FR-34, FR-63, NFR-01, NFR-02)

**Research split, disclosed (R18):**
- The editor research recommends **AvaloniaEdit** for v1 under Avalonia.
- The UI research recommends **CodeMirror 6 in NativeWebView**.
- Both recommend a spike.

| | A. CodeMirror 6 in Avalonia NativeWebView | B. AvaloniaEdit (native) | C. Embedded Neovim |
|---|---|---|---|
| Light live styling (FR-31) | Decorations support per-range styles (research). That Obsidian builds its live preview on CM6 is *unverified here* | Colorizers and element generators (research). Per-line font size is *unverified* | No |
| Line widgets and hidden anchor | Widget, replace and atomic-range decorations (research) | Element generators. Hiding needs a spike | Conflicts with widgets |
| Vim (OQ-14) | `@replit/codemirror-vim`, days | Own modal layer, weeks | Real Vim and the user's config, high effort, desktop only, *no prior art found* |
| Performance | Incremental, viewport-limited; webview start-up and bridge costs unknown | Native | Separate process |
| Costs | JS/TS glue (a justified NFR-05 exception), a C#↔JS bridge, WebKitGTK (LGPL) on Linux, Android webview unconfirmed | Pure C# | Licence conditions |
| Licence | MIT + MIT; WebKitGTK LGPL (conditions below) | MIT | Apache-2.0 + Vim licence |

**Editor abstraction, stated honestly (R10).** `IEditorSurface` covers:
- text and line/offset access
- change events
- a decoration API (line widgets, hidden ranges, styles)
- commands (insert anchor, reveal line)
- a **mode-provider hook**

Key handling stays **inside each implementation**. Vim under A runs in JS, so the abstraction doesn't route keystrokes through C#. Whether Neovim (C) could sit behind the same abstraction is **unverified**.

**Anchor recognition under A.** Anchors must be hidden synchronously on every edit, or they flash visible. So a tiny JS anchor recognizer runs inside CodeMirror. The C# parser (D5) still owns command semantics. The anchor grammar is shared through a set of test vectors that both implementations must pass.

**Spike (2–3 days, OQ-05), pass/fail against NFR-01 (R11):**

| Test | Pass threshold |
|---|---|
| Keystroke-to-screen time with a 200 KB note on Windows, macOS and Linux (WebKitGTK via XWayland) | < 16 ms at the 95th percentile |
| Cold start including webview initialization | < 2 s |
| Bridge round trip from parse result to decoration | < 50 ms, no visible flash of anchors |
| Status widget on a `%todo` line, hidden anchor: cursor skips it, copy/paste preserves it, including across notes | Works |
| Undo/redo across an anchor insertion (D4 rules) | Matches the D4 state table |
| IME (typing through an input method, e.g. Japanese or accent composition) | Works |

**Recommendation: run the spike, then choose. My prior leans A.** FR-31 and the open Vim question favour it. B is the fallback if A fails a threshold. Only the winner is built (R19).

**WebKitGTK conditions (LGPL-2.1, R12):**
- Link dynamically against the system library.
- Don't modify it.
- If a package bundles it (e.g. AppImage), ship its licence text and a source offer, and allow relinking.

Flatpak and distribution packages that use the system or runtime library meet this trivially. **Don't bundle WebKitGTK in an AppImage** without counsel review.

**Other web view conditions (`docs/dependencies.md`):**
- **WebView2 (Windows):** the Runtime is under a proprietary EULA with ambiguous redistribution terms. Detect it and install it through Microsoft's Evergreen bootstrapper. Never ship the Fixed Version.
- **Avalonia's web view control:** it's MIT only from **11.4.0 / 12.0.0** (versions 11.3.x need a paid licence), so pin it to ≥ 12.0.
- **Mobile platforms:** Android is supported. iOS is unverified.

### D3. Persistence (FR-01, FR-10, FR-24, FR-50, NFR-01, NFR-07, NFR-08, NFR-09)

| | A. PostgreSQL 18 + EF Core 10 + Npgsql | B. SQLite on the server (with Litestream backup) | C. SQL Server 2025 |
|---|---|---|---|
| Hierarchies | Recursive CTEs (+ optional `ltree`) | Recursive CTEs | Recursive CTEs, `hierarchyid` |
| Full-text search (FR-50) | Built in | FTS5 | Built in |
| Managed EU hosting | Many | None (a volume on one host) | Mostly Azure/AWS |
| Scale | Good | Single writer, single host | Good |
| Licence | PostgreSQL licence + MIT | Public domain | Express free up to 50 GB, then paid |

**Recommendation: A.**
- **Hierarchies:** stored as `parent_id` only, with no Postgres-only types in sync-facing tables.
- **Migrations:** one EF migrations set and one schema per module. They are applied by a migration bundle run as a separate step before the app starts (D12).
- **Performance (NFR-01, R uncovered):** indexes on `(owner, workspace_id, completed_at)` and `(parent_todo_id)`. Todo views use keyset pagination. The workspace tree loads in one query (at most thousands of rows) and is cached on the client. A seeded 50k-todo data set is part of the M2 performance test.

### D4. Linking scheme and anchor format (FR-33–FR-37, ADR-0004). Revised (R1–R4, R14, R15)

**Mechanism.** A visible token at the end of the line, `^` + **10 base32 characters** (50 bits), e.g. `%todo ask Jenny ^7k2m9qx4ab`. The editor hides the token and shows a status chip in its place.

**Alternatives considered:**
- An invisible zero-width marker: fragile across copy/paste and text normalizers.
- A server-side offset: breaks on edits and is impossible under encryption.

**Data model:**
- `TodoSource(todo_id, primary_note_id, anchor_id, status, revision)`: its **own entity with its own revision** and change-log entries. A note save never bumps the todo's revision (reviewer Q3).
- `AnchorOccurrence(note_id, anchor_id)`: the set of anchors present in each note, replaced in full on every note save.
- `anchor_id` is **globally unique**, enforced by a server unique index. On a collision at creation, the server returns a remapped id and the client rewrites the token. There is no client-side uniqueness check. Global scope also covers notes in shared workspaces (R4).

**Rules (independent of save order, R1):**
1. Every note save sends the **full set of anchors** present in the text (reviewer Q8). The server replaces that note's occurrences.
2. A todo's **primary** occurrence is in `primary_note_id`. If the primary note no longer contains the anchor and another occurrence exists, that one is **promoted**.
3. `status = source_removed` only when **no occurrence exists anywhere**. It becomes `linked` again as soon as one reappears (undo, paste).
4. Within one note, the first occurrence in document order is primary for display, and later duplicates show as **references**: status chip, no ownership.
5. **Pasting an anchor whose todo the user can't read** shows "todo not shared". It never relinks or reveals status (R15).

**Lifecycle of an anchored line (R3):**

| State | Meaning | Display | Transitions |
|---|---|---|---|
| Pending | Valid `%todo` line, not yet committed | Subtle "will create" hint | Commit, when the cursor leaves the line or the note is saved → Linked |
| Linked | Anchor present; the todo exists and is readable | Status chip; "title differs" marker if the todo was renamed, with a one-click "update todo title from line" | Delete the line → (no occurrence anywhere) source_removed |
| Reference | A second occurrence of an anchor | Chip, marked as a reference | Becomes primary if the primary disappears |
| Not shared | The anchor's todo isn't readable by this user | "Todo not shared" | None |
| Todo deleted | The todo is tombstoned | "Todo deleted" with a **Recreate** action | Recreate → Linked (new todo, new anchor) |

**Details:**
- **Commit and undo:** inserting the anchor is part of the **same undo step** as the edit that committed the line. One Ctrl+Z removes both, and the todo then has no occurrence. Redo restores them.
- **Editing after commit:** the todo keeps the title it had at commit (ADR-0004). Divergence is shown, not synced.
- **Prefix removed but anchor kept:** the link stays. The anchor, not the `%todo` prefix, carries the link.
- **Import of exported Markdown:** anchors of readable todos are treated as references. Unknown anchors are stripped.

**Saving note + new todos.** One API call: note content, the full anchor set, and the todos to create, using client-generated UUIDv7 ids. It runs as one transaction (D10).

**Conflicts (R2):**
- **A 409 on the note save** rejects the whole call, so no todos are created.
- **The client then fetches the server version** and shows compare/merge.
- **If the user saves a conflict copy instead:**
  - The copy is saved without creating todos. Its new `%todo` lines stay *pending*.
  - Its existing anchors become non-primary occurrences.
  - Deleting the copy later only removes those occurrences.
  - Pending lines are created when the user merges them into the surviving note.
- **Concurrent commits of "the same" line on two devices** create two todos. This is accepted: both show up after the merge, and the user deletes one.

**Encryption boundary (R14):**
- A `%todo … @workspace` line whose target is in an encrypted subtree, written in a plain note, would leave the encrypted todo's text in plaintext. The parser **blocks** this with a diagnostic.
- Moving a linked todo into an encrypted subtree warns that the source line stays plain.
- Both cases are added to ADR-0003's metadata-leak list.

**Deleting containers (uncovered FR-11/FR-36):**
- Deleting a note removes its occurrences. Its todos follow rule 3 plus the FR-36 dialog.
- Deleting a workspace tombstones its todos. Their anchors elsewhere show "todo deleted".

**Recommendation:** this design. It needs an ADR, since it completes ADR-0004.

### D5. Command syntax and parser (FR-32, FR-38, NFR-02, ADR-0003)

**Syntax options:**
- **A. `%command` at line start (or after a list marker), with sigil arguments** (recommended):
  - Example: `%todo ask #jenny about delivery @work/acme due:2026-03-25T14:00`
  - An unresolved `@x`/`#x` stays plain text, and `\@` escapes (R25).
- **B. The brief's flags** (`-d march 25 14:00`). Less readable mid-prose, and the end of a free-text date is ambiguous.
- **C. Markdown tasks become todos** (`- [ ] …`). Every ordinary checklist turns into todos, and there's no room for options.

**Parser:**
- **Library:** a pure C# library, `Notes.Syntax`, running on the client (6.2) with no UI or IO dependencies.
- **Scheduling:** it re-parses only the lines that changed, debounced (~150 ms) on a background task.
- **Extensibility:** an `ICommandHandler` registry keyed by command name (FR-38). Argument types are added when a second one is needed, not as a registry now (R19).
- **Dates:** ISO dates and a few relative words (`today`, `fri`, `+3d`).
- **Under CodeMirror:** anchors are handled by the JS recognizer (D2). Semantics stay in C#.

**Recommendation:** syntax A. The skeleton needs only `%todo <text>`, with no arguments.

### D6. API style (FR-02, FR-64, NFR-09, NFR-10)

| | A. REST/JSON + OpenAPI | B. gRPC (+ gRPC-Web) | C. GraphQL |
|---|---|---|---|
| Clients | All platforms, widgets, future web | Browser and widgets need extra work | Heavier server |
| Concurrency | `base_revision` in the body → **409** (R16) | Custom | Custom |
| Change feed | `GET /changes?since=` | Streaming | Subscriptions |

**Recommendation: A.**

**Write rules:**
- **Idempotency (R8):** every write carries a `client_mutation_id`. The server checks it **before** the revision check and replays the original response, so a lost response never causes a false conflict.
- **Creates (R15):** a create with an existing id returns 409. It never upserts, and never touches another owner's entity.
- **Completion (R22):** `POST /todos/{id}/complete` and `/uncomplete` are idempotent commands without `base_revision`, so toggling on two devices doesn't conflict.

**Endpoints:**
- resource endpoints
- `PUT /notes/{id}` with anchors and new todos (D4)
- `GET /changes?since=` (D7)
- later, server-sent events or SignalR as a "something changed" signal

**OIDC client library:** `Duende.IdentityModel.OidcClient` or OpenIddict's own client (same vendor as ADR-0002), licence and desktop support per `docs/dependencies.md` (R28).

**Refresh-token storage on the desktop (ADR-0002 follow-up):**
- macOS Keychain
- Windows DPAPI/Credential Manager
- Linux libsecret

No library is cleared yet, and Devlooped.CredentialManager fails (maintenance fee). Plan: put an `ITokenStore` interface in front, then either review `ktsu.CredentialCache` (MIT, low maturity) or write a thin wrapper over the OS APIs.

**OIDC client:** both candidates pass (Apache-2.0). `OpenIddict.Client.SystemIntegration` handles the browser launch and redirect, but its Linux behaviour is unverified. **Proposed:** OpenIddict's client, since it's the same vendor as the server (ADR-0002), and test it on Linux in M2a.

### D7. Sync model: what to build now (NFR-09, NFR-10, FR-62). Revised (R7)

| | A. Custom: change log + revisions + envelopes | B. Dotmim.Sync | C. CRDT-first (Yrs/Loro) |
|---|---|---|---|
| Works with E2EE | Yes | No (plaintext rows) | Yes, but compaction must happen on the client |
| Maturity in .NET | Our code, small | Mature | Young; no mobile binaries |
| Cost now | Low | Schema coupling | High |

**Recommendation: A. Build now:**
- client-generated UUIDv7 ids
- `revision`
- tombstones
- `client_mutation_id`
- one payload envelope **per entity** (D8)
- **Change log done right (R7):**
  - **Row contents:** `(seq, scope_id, entity_type, entity_id, revision, op)` only. **No payload**, so there's no second copy of content to erase.
  - **Ordering:** `seq` comes from a **per-user counter row**, incremented under a row lock inside the writing transaction. A reader using `since=` therefore can never skip a committed change. This serializes one user's writes, which is fine at this scale.
  - **Sharing later:** the counter becomes per shared root.
  - **Scope:** `scope_id` (the workspace root) is stored now, so the feed can later be filtered by membership and never shows ancestors (FR-14).
- local note drafts (C9)

**Later:**
- a local SQLite cache and outbox
- field-level merge rules
- an optional per-note CRDT

### D8. Encryption readiness and key scope (FR-61, ADR-0003, OQ-03, OQ-04). Revised (R5, R13, R20, R26)

**Build now:**
- **One payload envelope per entity** (R20): `payload`, `payload_format`, `key_id`, `alg`. All content fields of an entity (title, name, description, note text) live inside it.
- Server-stored settings (D9) use an envelope too.
- No server-side parsing or rendering of content.
- No content in logs (D12).
- An internal `UserId` separate from the IdP subject.
- Key tables reserved but empty.
- **Associated data (reviewer Q5):** `(entity_type, entity_id, key_version)`, **not** `workspace_id`, so moves never force re-encryption by themselves.

**Key scope (OQ-03).** **Note:** ADR-0003's Context says "one versioned key per encrypted subtree", and domain-model invariant 6 says the same. That matches option A. Choosing B or C means a new ADR that refines ADR-0003 and updates invariant 6.

| | A. One key per encryption root (as in ADR-0003) | B. One key per workspace, wrapped by the parent's key | C. B + a content key per item, wrapped by its workspace key (Proton node-key model) |
|---|---|---|---|
| Share a sub-workspace | Hand over the root key (over-sharing) or re-encrypt the subtree | Share that node's key | Same as B |
| Move a workspace inside the encrypted tree | Nothing | Re-wrap one key | Re-wrap one key |
| Move a todo or note between workspaces (FR-21, FR-37, triage) | Nothing | **Re-encrypt the content** on the client | Re-wrap the item key |
| Complexity | Low | Medium | Medium-high (one extra wrapped key per item) |

**Recommendation: C.** Moving items between workspaces is a core action (inbox triage, FR-37), and sharing sub-workspaces is required (FR-14). C is the only option where neither requires re-encrypting content.

**C details:**
- **Moving across the plain/encrypted boundary** still re-encrypts on the client.
- **Sharing:** the workspace key is wrapped to each member's X25519 public key.
- **Member removal:** creates a new key version. New items use it, and old items are lazily re-wrapped.
- **Crypto library:** NSec (MIT) over libsodium (ISC), after a mobile spike.
- **Key verification (Later):** a server substituting a public key during sharing is a known attack. Key verification (e.g. a safety number) goes into the sharing design (R26).

**GDPR erasure from backups (OQ-04):**

| | A. Short backup retention + a deletion journal | B. Server-held per-user data keys from v1 (crypto-shredding) |
|---|---|---|
| How | Backups kept ≤ 30 days. Deletions are recorded in a journal **stored outside those backups** and re-applied after any restore | Each user's content is encrypted with a server-held key. Erasure deletes the key |
| Cost now | Low | Medium |
| Guarantee | Erased everywhere within ≤ 30 days | Immediate |

**Recommendation: A for v1. Revisit before launch, with a legal opinion.**

Correction from rev. 1 (R13): opt-in E2EE gives crypto-shredding only for **unshared** encrypted subtrees. In shared ones, other members still hold keys.

**Shared-workspace erasure (R13, NFR-07). Direction, decided before sharing (new OQ):**
- Items are owned by their **creator**. The workspace is owned by the sharer.
- When the workspace owner erases their account, options are:
  - (a) transfer the workspace to a member
  - (b) delete the subtree, after members are warned and offered an export
  - (c) detach members' own items into their personal space
- **Proposed:** (a) if a member accepts, otherwise (c) followed by (b).

### D9. Configuration (FR-65, brief 6.7, C1)

| | A. YAML files per device | B. Server-stored typed settings + settings UI + YAML view | C. YAML text synced to the server |
|---|---|---|---|
| Mobile | Poor | Good | Poor |
| Follows the user | No | Yes | Yes |

**Recommendation: B.**
- **Skeleton:** a minimal local `settings.yaml` holding the server URL and log level.
- **Next:**
  - settings stored on the server per user, inside an envelope, behind a typed C# model with defaults
  - a settings UI
  - desktop can open the settings as YAML (YamlDotNet, MIT), validated against the same schema with **NJsonSchema** (MIT). JsonSchema.Net is excluded: its NuGet binary carries a maintenance-fee agreement
- **No per-device overrides** until a requirement asks for them (R19).
- **Configurable, initially:** default workspace, quick-capture shortcut, editor font and theme, and date format.

### D10. Solution structure, module boundaries and the cross-module transaction (NFR-12, C4). Revised (R6)

| | A. One repo; per module `Contracts` + implementation; one schema and `DbContext` per module | B. One server project, folders per domain | C. Services from the start |
|---|---|---|---|
| Boundary enforcement | Compiler (references) + architecture tests | Convention | Network |
| Cost | Moderate | Lowest | Highest |

**Recommendation: A.**

- **Server modules:**
  - Now: `Identity`, `Workspaces`, `Todos` (owns `TodoSource`, `AnchorOccurrence`), `Notes`, `Changes`
  - Next: `Tagging`, `Search`
  - Later: `Sharing`, `Keys`, `Reminders`
- **Client projects:**
  - `Client.Core`: API client, view models, draft store
  - `Notes.Syntax`
  - `Editor.Abstractions` + the **spike winner only**
  - `Desktop`

**Cross-module transaction (saving a note together with its new todos):**

| | A. Host-owned unit of work | B. No composite transaction |
|---|---|---|
| How | Per request, the host opens one `NpgsqlConnection` + transaction. It is registered in DI as an infrastructure service. Every module's `DbContext` is configured from it inside that module's own infrastructure code, so **module contracts never mention EF or connection types**. Each module appends its own change rows by calling the `Changes` contract in the same unit of work | The client calls "create todos" (idempotent), then "save note". The ids are client-generated, so a retry is safe. Between the two calls, the todos exist without an occurrence (status `pending_source`) |
| Atomic for the user | Yes | No. A crash between the calls leaves pending-source todos, which are reconciled on the next save |
| After extraction into services | Becomes a saga or compensation (not just an outbox) | Already works the same way |
| Fit with the later offline outbox | The outbox replays one composite command | The outbox replays the two calls |

**Recommendation: A** (atomic user experience; this is a monolith today). Record it in an ADR as the one documented exception to "no shared infrastructure across modules".

**Architecture tests:** NetArchTest or ArchUnitNET, licence per `docs/dependencies.md`.

```mermaid
flowchart LR
  subgraph Desktop["Desktop client (Avalonia)"]
    UI[Views / ViewModels] --> Core[Client.Core + draft store]
    UI --> Ed[Editor.Abstractions]
    Ed --> Impl[Editor implementation: spike winner]
    UI --> Syn[Notes.Syntax parser]
  end
  Core -- "REST + OIDC" --> Host
  subgraph Server["Server container (ASP.NET Core)"]
    Host[API host + use cases + unit of work] --> Id[Identity / OpenIddict]
    Host --> Ws[Workspaces]
    Host --> Td[Todos + TodoSource + AnchorOccurrence]
    Host --> Nt[Notes]
    Ws & Td & Nt --> Ch[Changes]
  end
  Server --> PG[(PostgreSQL: schema per module)]
```

### D11. Workspace tree vs todo tree (brief 6.3, OQ-01, FR-10, FR-24)

| | A. Two trees with clear rules | B. One generic node tree |
|---|---|---|
| Rules | A workspace is a place: the boundary for sharing, encryption and notes. A list todo is a decomposable task. A todo's children are always in its workspace | Anything contains anything |
| Share a single list | Promote it into its own workspace (one action, Later) | Share any node |
| Invariants and keys (D8) | Simple | Blurred |

**Recommendation: A.**
- **Rule of thumb:** if you'd share it, encrypt it separately, or put notes in it, it's a workspace. If it's done when its children are done, it's a list.

### D12. Operational basics in the skeleton (brief 6.6, OQ-09, NFR-13)

| | A. Minimal now | B. Full observability now | C. Nothing until phase 3 |
|---|---|---|---|
| Contents | JSON logs to stdout (built-in, no dependency); a correlation ID per request; `/health/live` and `/health/ready`; migration bundle run as a separate step; content-free logging rule **with enforcement** | A + OpenTelemetry, a log backend, dashboards | None |

**Content-free logging enforcement (R24):**
- EF sensitive-data logging is off.
- No request-body logging.
- Exceptions are logged without the payload.
- An integration test fails if a log line contains a known payload marker.

**CI licence gate** (from the license audit):
- A CI step scans the NuGet and npm lockfiles.
- It fails on non-permissive licences and on maintenance-fee agreements.
- It generates a notices file. This is needed because JS minifiers strip licence comments.

**Recommendation: A** plus the licence gate. OpenTelemetry and a log backend come in phase 3.

### D13. Tags and categories in shared workspaces (brief 6.8, OQ-10). Later; direction only

| | A. All tags private | B. Private tags + workspace-shared categories | C. Mapping between users' categories |
|---|---|---|---|
| Complexity | Low | Medium | High |

**Recommendation: B.**
- **Ambiguous `#jenny`:** resolved on the client. One match → use it. Several → inline picker. None → create a free-standing tag.
- **Under encryption:** tag reference ids leak grouping (known metadata leak).

---

## Not yet covered (tracked)

- **Reminders (OQ-12):** server, client or both. The change log and deadline fields already support either. To be decided before the reminders milestone.

## Over-engineering check (brief 6.10)

| Abstraction or idea | Serves | Verdict |
|---|---|---|
| Note storage / object-storage abstraction | none yet | **Drop** (C2, Q-B) |
| YAML for "most things" | FR-65 (vague) | **Narrow** (D9) |
| Generic node tree | none | **Avoid** (D11) |
| Sync framework / CRDT now | FR-62 (Later) | **Avoid** (D7) |
| Message bus / outbox | none until extraction | **Avoid** |
| Two editor implementations | D2 spike only | **Build only the winner** |
| Argument-parser registry, per-device settings, encrypted export/reminder variants | none now | **Defer** (R19) |
| Editor abstraction (no key chain) | FR-63, D2 fallback | Keep, thin |
| Command handler registry | FR-38 | Keep |
| Envelope per entity, separate key tables, AD format | FR-61, NFR-11 | Keep (cheap now) |
| Change log + `/changes` | NFR-09 | Keep |
| Anchor occurrence table | FR-33, FR-35 (R1) | Keep: needed for correctness |
| Host unit of work | D4 atomic save | Keep; documented exception |
| Local draft file | ADR-0005 intent, C9 | Keep; small |

---

## Questions for the user

- **Q-A.** Note version history (C8): none in v1, the last N versions, or full history?
- **Q-B.** Drop the object-storage abstraction until attachments exist (C2)?
- **Q-C.** Is Avalonia's build-time telemetry (developer machines and CI only) acceptable? If not, we block it at the network level in CI, or that becomes a factor against Avalonia.
- Decisions needed: D1–D13. The ones that matter most: **D2** (approve the spike), **D4**, **D8** (option C would refine ADR-0003), **D10** (unit of work) and **D11**.

## License audit summary (`docs/dependencies.md`)

- **Pass (about 38):**
  - **Client:** Avalonia, AvaloniaEdit (now `Avalonia.AvaloniaEdit`), CodeMirror + Lezer, codemirror-vim, Microsoft.Data.Sqlite, NSec/libsodium, YamlDotNet, NJsonSchema, both OIDC clients.
  - **Server:** PostgreSQL, Npgsql, EF Core 10, ASP.NET Core Identity, OpenIddict.
  - **Test:** NetArchTest, ArchUnitNET.
- **Fail as proposed:**
  - JsonSchema.Net and Devlooped.CredentialManager (maintenance-fee binaries).
  - Avalonia web view 11.3.x (paid). Pin it to ≥ 12.0.
- **Conditional:**
  - WebKitGTK (LGPL; don't bundle it)
  - WebView2 Runtime (proprietary EULA; use the bootstrapper)
  - Neovim (ship the unmodified binary + licence texts + LGPL source offer)
  - SQLCipher (attribution; the .NET bundle is unmaintained, so choose a build before adopting it)
  - Zitadel (AGPL; fallback only, and Keycloak is cleaner)
- **Version fit:** use Npgsql and its EF provider **10.x** with EF Core 10. MAUI 11 needs .NET 11.
- **Privacy flag:** `Avalonia.BuildServices` sends anonymous **build-time** telemetry, and opting out reportedly needs a paid licence. It affects developer machines and CI, not end users. **Question Q-C.**
- **Unverified:** native SkiaSharp/HarfBuzz notices, iOS support of the web view, the Linux engine (WPE vs WebKitGTK; the spike settles it).

## Review log (architecture-reviewer, rev. 1 → rev. 2)

| Finding | Severity | Resolution |
|---|---|---|
| R1 Anchor links depend on save order | blocker | Occurrence table, full anchor set per save, promotion rule (D4) |
| R2 Conflict copy breaks links | blocker | Explicit conflict path; pending lines in copies (D4) |
| R3 Anchor lifecycle undefined | major | State table, undo rule (D4) |
| R4 Anchor uniqueness and length | major | 10 characters, global unique index, server remap (D4) |
| R5 D8-B contradicts ADR-0003 | major | Conflict stated; option C added; AD without workspace id (D8) |
| R6 Cross-module transaction underspecified | major | Unit of work vs no composite transaction; saga noted (D10) |
| R7 Change feed can skip changes / holds payload | major | Per-user counter under row lock; no payload; scope column (D7) |
| R8 Retries cause false conflicts | major | Mutation id checked first (D6) |
| R9 Unsaved notes lost when offline | major | Local drafts (C9) |
| R10 Key chain in C# not viable with CodeMirror | major | Abstraction restated; JS anchor recognizer (D2) |
| R11 Spike doesn't test NFR-01 | major | Spike thresholds (D2) |
| R12 WebKitGTK LGPL conditions missing | major | Conditions stated (D2); WebView2 sent to the auditor |
| R13 Shared-workspace erasure | major | Ownership direction + correction (D8) |
| R14 Encrypted todo text in plain notes | major | Block + warn (D4) |
| R15 Authorization on client ids and anchors | major | Create never upserts; "todo not shared" (D4, D6) |
| R16–R28 | minor | Fixed inline (409, D1 reasoning, research split, deferred abstractions, envelope per entity, Q-B, completion commands, recurrence ids, logging enforcement, escaping, key substitution, cross-references, licences sent to the auditor) |
| Uncovered: NFR-01 views, FR-11/FR-36 deletes, reminders, token storage | — | D3, D4, "Not yet covered", D6 |
