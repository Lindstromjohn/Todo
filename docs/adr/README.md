# Architecture decision records

| # | Title | Status | Date |
|---|---|---|---|
| [0001](0001-hosted-saas-only.md) | Offer the server as hosted SaaS only | Accepted | 2026-12-02 |
| [0002](0002-embedded-oidc-with-openiddict.md) | Embedded OIDC server (ASP.NET Core Identity + OpenIddict), real login in the skeleton | Accepted | 2026-12-02 |
| [0003](0003-opt-in-e2ee-per-workspace-subtree.md) | End-to-end encryption is opt-in, per workspace subtree | Accepted (key scope superseded by 0013) | 2026-12-02 |
| [0004](0004-note-todo-link-semantics.md) | Note–todo link semantics: the todo owns its state, and the link survives edits | Accepted | 2026-12-02 |
| [0005](0005-optimistic-concurrency.md) | Optimistic concurrency on every write | Accepted | 2026-12-02 |
| [0006](0006-avalonia-12-client-ui.md) | Use Avalonia 12 as the client UI framework | Accepted | 2026-12-02 |
| [0007](0007-choose-editor-by-macos-spike.md) | Choose the editor through a macOS spike, with an early Linux test in the skeleton | Accepted | 2026-12-02 |
| [0008](0008-postgresql-ef-core.md) | PostgreSQL with EF Core 10 and Npgsql 10.x | Accepted (versions superseded by 0022) | 2026-12-02 |
| [0009](0009-anchor-tokens-with-occurrence-tracking.md) | Link note lines to todos with anchor tokens and server-side occurrence tracking | Accepted (collision clause superseded by 0020) | 2026-12-02 |
| [0010](0010-command-syntax-and-client-parser.md) | Command syntax: %command with sigil arguments, parsed on the client in C# | Accepted | 2026-12-02 |
| [0011](0011-rest-api-with-idempotent-writes.md) | REST/JSON API with OpenAPI, idempotent writes and a change feed | Accepted | 2026-12-02 |
| [0012](0012-custom-sync-foundations.md) | Build custom sync foundations now; no sync framework or CRDT | Accepted | 2026-12-02 |
| [0013](0013-per-item-keys-wrapped-by-workspace-keys.md) | Encryption key hierarchy: per-item keys wrapped by per-workspace keys | Accepted | 2026-12-02 |
| [0014](0014-backup-retention-and-deletion-journal.md) | GDPR backup erasure: 30-day backup retention plus a deletion journal | Accepted | 2026-12-02 |
| [0015](0015-server-stored-typed-settings.md) | Configuration: server-stored typed settings, a settings UI and an optional YAML view | Accepted | 2026-12-02 |
| [0016](0016-modular-monolith-with-host-unit-of-work.md) | Modular monolith with a host-owned unit of work for note saves | Accepted | 2026-12-02 |
| [0017](0017-separate-workspace-and-todo-trees.md) | Keep workspaces and list todos as two separate trees with clear rules | Accepted | 2026-12-02 |
| [0018](0018-minimal-ops-basics-in-skeleton.md) | Minimal operational basics in the walking skeleton | Accepted | 2026-12-02 |
| [0019](0019-codemirror-6-desktop-editor.md) | Use CodeMirror 6 in Avalonia's NativeWebView as the desktop editor | Accepted | 2026-12-03 |
| [0020](0020-note-save-and-anchor-protocol.md) | Note save and anchor protocol: atomic snapshots, collision rejection, guarded promotion | Accepted | 2026-12-03 |
| [0021](0021-code-standards.md) | Code standards: feature folders, Result values, minimal APIs, DbContext directly, CommunityToolkit.Mvvm, xUnit v3, fakes | Accepted | 2026-12-03 |
| [0022](0022-target-dotnet-11.md) | Target .NET 11 (EF Core 11, Npgsql 11.x); both .NET 10 and 11 supported to Nov 2028 | Accepted | 2026-12-04 |
| [0023](0023-branch-strategy-and-ci-triggers.md) | GitHub Flow with merge commits; CI on pull requests and on main | Accepted | 2026-12-04 |
| [0024](0024-public-repository-all-rights-reserved.md) | Make the repository public, with all rights reserved | Accepted | 2026-12-04 |
| [0025](0025-licence-gate-and-notices.md) | Licence gate with nuget-license; third-party notices from a small in-house tool | Accepted | 2026-12-08 |
| [0026](0026-native-components-in-notices.md) | Native components are reviewed entries, not allow-list licences; notices print each licence text once | Accepted | 2026-12-08 |
| [0027](0027-correlation-id-request-logging-openapi.md) | W3C trace ID as correlation ID; allow-listed request logging; OpenAPI served in Development only | Accepted | 2026-12-08 |
