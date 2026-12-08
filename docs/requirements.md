# Requirements

Source: `docs/brief.md` plus the user's answers of 2026-12-02 (questions Q1–Q16, see `docs/STATUS.md` history and the ADRs).

**Scope labels**
- **Now:** build in the walking skeleton (phase 2).
- **Next:** build in phase 3 or an early feature milestone (phase 4). The design must already allow it.
- **Later:** design for now, build later. The data model and API must not block it.
- **Out:** out of scope for now.

## Functional requirements

### Users and accounts

| ID | Requirement | Scope |
|---|---|---|
| FR-01 | Every entity is owned by a user. The data model supports many users from the start. | Now |
| FR-02 | A user logs in with a real OIDC flow (authorization code + PKCE, refresh tokens). The skeleton has a single seeded account (ADR-0002). | Now |
| FR-03 | Self-service sign-up, multiple accounts, passkeys. | Later |

### Workspaces

| ID | Requirement | Scope |
|---|---|---|
| FR-10 | Workspaces form a tree of unlimited depth under a user. | Now |
| FR-11 | A user can create, rename, nest (move) and delete workspaces. | Now (delete: Next) |
| FR-12 | A user has one default workspace for new todos. | Now |
| FR-13 | The target workspace can be changed quickly while capturing a todo (picker with keyboard search). | Now |
| FR-14 | Sharing a workspace shares its whole subtree (sub-workspaces, todos, notes) and nothing above it. | Later |

### Todos

| ID | Requirement | Scope |
|---|---|---|
| FR-20 | Create a todo and mark it completed or not completed. | Now |
| FR-21 | A todo belongs to exactly one workspace. It can be moved to another workspace. | Now (move: Next) |
| FR-22 | Completed todos are hidden from default views, can be shown with a filter, searched and restored, and are kept indefinitely. | Now (filter: Next) |
| FR-23 | Optional deadline: either a date ("floating", the same calendar day in any time zone) or a date and time (stored as a UTC instant plus the IANA time zone it was set in). | Next |
| FR-24 | A todo can be a list: child todos to any depth. Each list can be viewed on its own. | Next |
| FR-25 | Recurring todos, with completion history kept per occurrence. Semantics are still open (OQ-11). | Later |
| FR-26 | Desktop quick capture: an in-app capture box reachable by one keyboard shortcut. It targets the default workspace or a quickly picked one. | Now |
| FR-27 | Global desktop hotkey and tray icon for quick capture. Best effort on Wayland. | Next |
| FR-28 | Mobile quick capture and a cross-workspace todo view. | Later |
| FR-29 | Home-screen widget: one tap creates a todo. | Later |
| FR-75 | Delete a todo (tombstone), with an undo toast. No trash or undelete view in v1. Completing a todo also offers undo. | Now |

### Notes and inline commands

| ID | Requirement | Scope |
|---|---|---|
| FR-30 | Create and edit Markdown notes in a workspace. | Now |
| FR-31 | Editor style: Markdown source with syntax highlighting and light live styling (bold looks bold, larger headings, dimmed markers). Line-based, not WYSIWYG. The editor is CodeMirror 6 (ADR-0019). Markdown markers (`###`, `**`) are hidden except on the line being edited (Obsidian-style). | Now (highlighting), Next (live styling, hidden markers) |
| FR-32 | The `%todo` inline command creates a todo in the note's workspace. | Now |
| FR-33 | A todo created from a note links to its source line. The link can be followed both ways: todo → note line, and line → todo. | Now |
| FR-34 | The todo owns its own text and state after creation. The note line keeps its original wording, and the editor shows the linked todo's live status (and current title if it differs) next to the line (ADR-0004). | Now (status), Next (title) |
| FR-35 | If a `%todo` line is deleted, its todo survives and is marked "source removed". Undo in the editor restores the link (ADR-0004). | Now |
| FR-36 | If a note is deleted, the user chooses whether to keep, complete or delete its open todos (ADR-0004). | Next |
| FR-37 | A note-linked todo can be moved to another workspace (F2) or under another parent todo (F4), and keeps its link. Users without access to the note see "source not shared" (ADR-0004). | Next |
| FR-38 | Further commands and syntax (tags, deadline, target workspace) can be added through a command-handler registry. | Next |
| FR-39 | A note can be exported as Markdown. | Next |
| FR-68 | Several notes open at once in tabs; each tab keeps its cursor, scroll position and undo history. | Next |
| FR-69 | Several editors visible at once (split panes); a note can be dropped onto a pane to open it there. | Next |
| FR-70 | A tree of the workspace's notes (and sub-workspaces) beside the editor; dragging a note into the text inserts a link. | Next |
| FR-71 | Per-note todo view: a `%todos` line renders a live list of the note's todos inside the text, and/or a side panel. | Next |
| FR-72 | Desktop view of all todos across workspaces. | Next |
| FR-73 | Nested lists (sublists): Tab/Shift+Tab indent, Enter continues the list. Whether an indented `%todo` creates a child todo is OQ-23. | Next |
| FR-74 | Fenced code blocks (```` ``` ````) are recognised and highlighted by language. | Next |

### Tags and categories

| ID | Requirement | Scope |
|---|---|---|
| FR-40 | Free-standing tags and tags in user-managed categories. Each category has a short description. | Next |
| FR-41 | Tags apply to todos and notes. | Next |
| FR-42 | Unannotated-todos view. Each todo can be tagged, or accepted as intentionally unannotated, which removes it from the view. | Next |
| FR-43 | Category view and tag (item) view. | Next |

### Search and views

| ID | Requirement | Scope |
|---|---|---|
| FR-50 | Full-text search across notes and todos. It runs on the server for unencrypted workspaces, behind an interface that a client-side index can replace for encrypted ones. | Next (first feature milestone) |
| FR-51 | Sorting and filtering of todo views. Details are open (OQ-08). | Next |

### Other

| ID | Requirement | Scope |
|---|---|---|
| FR-60 | Deadline reminders (mobile push, desktop alerts). | Later |
| FR-61 | Opt-in end-to-end encryption per workspace subtree (ADR-0003). | Later |
| FR-62 | Real-time collaboration and offline sync. | Later |
| FR-63 | Vim mode in the editor. The required depth is open (OQ-09). | Later |
| FR-64 | Web client. | Out (API stays web-friendly) |
| FR-65 | Configuration: only what a requirement names is configurable. Per-user typed settings are stored on the server, with a settings UI and an optional YAML view on desktop (ADR-0015). The skeleton has a local `settings.yaml` (server URL, log level). | Now (minimal), Next (rest) |
| FR-66 | Note version history (restore older versions). | Out for v1 (Q-A); the notes table must allow adding a revision table later |
| FR-67 | Attachments and large files via object storage. There is no storage abstraction until this is built (Q-B). | Later |

## Non-functional requirements

| ID | Requirement | Scope |
|---|---|---|
| NFR-01 | Performance: notes up to 200 KB stay smooth; up to 50,000 todos per user; **editor work per keystroke < 16 ms (p95), with the result visible within one frame of the editor's web view** (reworded 2026-12-03, ADR-0019; the web view draws at ~60 Hz); desktop cold start < 2 s; todo views load < 200 ms. | Now (measured from skeleton on) |
| NFR-02 | Parsing never blocks typing. It runs incrementally or in the background on the client. | Now |
| NFR-03 | Desktop platforms: Windows 10+, macOS 13+, Linux (Ubuntu 22.04+, current Fedora) on X11, or on Wayland through XWayland. Native Wayland when the framework supports it stably. | Now |
| NFR-04 | Mobile: Android first, iOS later. Share logic (models, API client, parser, view models). Mobile UI may have its own screens. Widgets may be native (Kotlin/Swift). | Later |
| NFR-05 | Language: mainly C#. Exceptions must be justified: the editor package is TypeScript on CodeMirror 6 (ADR-0019); home-screen widgets in Kotlin/Swift (Later). | Now |
| NFR-06 | Licensing: dependencies must allow closed-source commercial distribution of the clients. The server is not distributed (hosted SaaS only, ADR-0001), but no modified AGPL code may run in it. | Now |
| NFR-07 | GDPR: data export, erasure (including from backups and shared workspaces), data minimization, EU hosting possible. No note or todo content in server or client logs. | Now (logging rule), Next (export, erasure and deletion journal in M3a; shared-workspace erasure with sharing) |
| NFR-08 | Server is containerized and host-agnostic. | Now |
| NFR-09 | Offline-ready: client-generated UUIDv7 IDs, a revision on every mutable entity, tombstones, a server change log and idempotent mutations (see `docs/research/sync-and-e2ee.md`). | Now |
| NFR-10 | Concurrency: every save carries its base revision. A stale save is rejected, and the client shows a compare/merge prompt or saves a conflict copy. Nothing is lost silently (ADR-0005). | Now |
| NFR-11 | Encryption-ready: content is stored in a payload envelope (format, key id, algorithm). Note parsing runs on the client. Login is separate from key material. | Now (structure) |
| NFR-12 | Code quality: modules by domain, explicit interfaces, nullable enabled, warnings as errors, tests with features, CI on every pull request and on `main` (ADR-0023). | Now |
| NFR-13 | Operational basics: JSON logs with correlation IDs, health endpoints, separate migration step, enforced content-free logging (ADR-0018). OpenTelemetry and a log backend in phase 3. | Now (basics), Next (rest) |
| NFR-14 | Unsaved note buffers are kept in a local draft file and restored after a crash or restart, so a lost connection never loses typing (ADR-0012). | Now |
| NFR-15 | CI licence gate: fails on non-permissive licences or maintenance-fee agreements in NuGet/npm lockfiles, and generates a notices file (ADR-0018, ADR-0025, ADR-0026). | Now |
