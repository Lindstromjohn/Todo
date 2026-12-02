# Future offline sync model and end-to-end encryption: what must be in place now
Date researched: 2026-12-02

Scope: brief sections 2, 3 (Encryption), 4 (Decided so far), 6.1, 6.2, 8. Items marked "unverified" were not confirmed against a primary source in this session.

## Summary and recommendation

Do not adopt a sync framework or CRDT library now. Frameworks that need to read row data on the server (Dotmim.Sync, PowerSync sync rules) conflict with E2EE. The CRDT bindings for .NET are young, and none of the ones found lists Android or iOS native binaries. Recommend a custom, simple model that works with opaque encrypted payloads: client-generated UUIDv7 ids, a server-assigned change sequence (change log), per-entity revision numbers with optimistic concurrency, tombstones, idempotent client mutations, and a payload "envelope" (format, key id, algorithm) so the server never interprets content. Notes sync as whole encrypted blobs with a client-side merge or conflict copy. A per-note CRDT (Yjs via Yrs, or Loro) stays an optional later upgrade, carried as encrypted update blobs in the same envelope. For E2EE, use a plain key-wrapping hierarchy (user key, per-workspace keys wrapped to members' public keys) rather than Megolm or MLS. Use libsodium (NSec) plus BCL AES-GCM/HKDF, after verifying mobile support in a spike. The "must do now" list is at the end of the Candidate notes.

## Comparison table

### Sync approaches

| Candidate | Fit with E2EE (server cannot read content) | Version / date / activity | Platforms (.NET) | Licence | Main limits | Adoption effort in C# |
|---|---|---|---|---|---|---|
| A. Custom change log + row versions + LWW / field-level merge (recommended) | Good. Server only orders and stores opaque blobs; structural fields (deadline, completed, parent) merged per field. | n/a (our code) | Anything | n/a | We write it; notes need client-side merge | Medium; small API (push mutations, pull changes since cursor) |
| B. Dotmim.Sync | Poor. Works by tracking tables in the database (triggers) and replicating rows; server DB must hold readable rows to do anything beyond blob copy. | NuGet Dotmim.Sync.Core 1.3.0, updated 2025-03-13; about 492K downloads; .NET 6 / netstandard2.0 / net8.0 | SQL Server, MySQL, SQLite, PostgreSQL providers; client on any .NET | MIT (repo shows MIT file; NuGet page shows none) | Row/table replication, not per-user/per-workspace filtering by encrypted scope; tied to our DB schema; conflict policy coarse (not verified) | Medium; but couples schema and sync |
| C. PowerSync | Partial. Sync rules run on the PowerSync service and need to read the source DB; encrypted payload columns work, but filtering is limited to plaintext structure. Writes go through our own API. | .NET SDK in beta (0.1.x on NuGet, 1.0.1-dev prereleases; v0.1.2 2026-05-07 added Mac Catalyst); targets .NET 8/9/10, MAUI (iOS, Android, Windows), WPF; Avalonia not mentioned | Backends: Postgres, MongoDB, MySQL, SQL Server | SDK: Apache-2.0. Service: Apache-2.0 shown on repo page (check the LICENSE file) | Extra moving part to host (EU hosting must be self-hosted); beta .NET SDK; needs Postgres/MySQL/SQL Server/Mongo as source | Medium-high; a second sync service to operate |
| D. Electric (now "Postgres Sync") | Read path only (Postgres to clients); writes go through our API | No official .NET client found | TypeScript client official | Not checked | No .NET client | Not viable for a C# client without writing a protocol client |
| E. Yrs bindings: YDotNet (Yjs-compatible CRDT) | Works if only encrypted update blobs pass through the server (server cannot merge, only relay and store; compaction must be done by clients) | YDotNet 0.7.0 (2026-11-10), about 104K downloads; README says early, API may change | Native packages for Windows, Linux, macOS only; no Android/iOS native package found; targets .NET 10 | MIT | No mobile native binaries listed; encrypted-update compaction needs a client-side snapshot protocol | Medium-high |
| F. Loro via LoroCs (community, UniFFI) | Same as E | LoroCs 1.19.1 (2026-11-26), about 9.2K downloads total; "very bare bones", API subject to change | Windows, Linux, macOS (x64, x86, arm64); Android/iOS not mentioned | MIT | Community binding, tiny user base, thin API | High |
| G. Automerge via community C# wrapper (Automerge.Windows.CSharp 0.6.1) | Same as E | Community, Windows-focused; official Automerge lists no C# binding | Windows | Not checked | Not a credible production base | High |
| H. Pure-.NET CRDT libs (e.g. Bit.Bcrdt, Weft.Core) seen in search | Not assessed | Pre-release or small | .NET | Not checked | Not assessed beyond existence | Not assessed |

### E2EE building blocks

| Candidate | What it gives | Version / activity | Platforms | Licence | Limits |
|---|---|---|---|---|---|
| BCL System.Security.Cryptography | AES-GCM, AES-CBC, ChaCha20Poly1305, HMAC, HKDF, PBKDF2, RNG, ECDH P-256/384/521, RSA, ECDSA | Part of .NET; docs updated 2026-11-25 | AES-GCM: all but Browser, iOS/tvOS/MacCatalyst marked partial (supported from .NET 9, 16-byte tag only on Apple). ChaCha20Poly1305: Windows 10 build 20142+, Linux OpenSSL 1.1.0+, macOS yes, iOS partial (.NET 9+), Android API 28+. | MIT (.NET runtime) | No Argon2, no X25519/Ed25519 in the platform table, no XChaCha20. Check `IsSupported` at runtime. |
| NSec.Cryptography (libsodium wrapper) | X25519, Ed25519, XChaCha20-Poly1305, Argon2id (via libsodium), BLAKE2, HKDF, sealed-box style building blocks (confirm exact API) | 26.4.0 current on NuGet; repo marked actively maintained | Windows/Linux/macOS expected; Android/iOS not confirmed by what I read | MIT (libsodium is ISC, per secondary source) | Native dependency per RID; mobile packaging needs a spike |
| Sodium.Core | Thin libsodium wrapper (sealed boxes, secretbox, Argon2) | 1.4.1; "latest release about 1 month ago" per aggregator; main author reportedly no longer sole maintainer | .NET Standard 2.0; native libsodium via package | MIT | Lower-level API, less type-safe than NSec |
| Konscious.Security.Cryptography.Argon2 | Managed Argon2id | 1.3.1; MIT per secondary source | Managed, so runs anywhere .NET runs (Xamarin.iOS listed as computed target) | MIT (secondary source) | Slower than native; fork TopSecret.Cryptography.Argon2 2.1.6 also MIT |
| BouncyCastle (not researched in depth) | Managed everything incl. Argon2, X25519 | Unverified | Unverified | Unverified | Listed only as a fallback to check; DotnetMls depends on it |
| Key-management models | Proton (share key + per-node keys), Bitwarden (org key wrapped to members), Standard Notes (master key wraps item keys; shared vaults reportedly X25519, unconfirmed) | n/a | n/a | n/a | See notes |
| MLS (RFC 9420) in .NET | DotnetMls 0.1.0-beta.7 (pure C#, net9.0, uses BouncyCastle); NostrNet.Marmot (OpenMLS FFI); no official OpenMLS C# binding | Pre-release | Windows/Linux/macOS via FFI | Not checked | Immature; chat-oriented complexity |

## Candidate notes

### Sync A. Custom change log (recommended direction)
- Server table `change_log(seq bigserial, user/workspace scope, entity_type, entity_id, revision, op, payload_envelope, client_mutation_id, server_time)`. Clients pull "changes since cursor `seq`" and push mutations.
- Each entity has a `revision` (server-incremented). Writes carry `base_revision`; mismatch returns 409 plus current server state; the client merges and retries. This works whether the payload is plaintext or ciphertext, because merge happens on the client.
- Structural fields visible to the server under the E2EE split (parent, workspace, deadline, completed, tag refs) can be merged per field (separate field timestamps or a hybrid logical clock) so "completed on phone" and "title edited on desktop" do not clash. Encrypted fields are merged on the client after decryption.
- Notes in v1: whole-note encrypted blob, last-writer-wins with base revision check. On conflict, the client offers a three-way text merge (using the common ancestor it holds) or keeps a conflict copy. Notes are tens of KB (brief 6.4), so whole-blob sync is cheap.
- Change log must exist from v1 even though clients are online-only: it also drives reminders, widgets, audit and future sharing.

### Sync B. Dotmim.Sync
Mature (about 1K stars on GitHub, 1,962 commits, still active in 2026). It is attractive for plaintext SQL-to-SQLite replication, but it tracks changes in plaintext tables and gives no help for encrypted payloads or workspace-key scopes. Not recommended given E2EE is a stated future goal. Licence: MIT per repo.

### Sync C. PowerSync
Closest to a ready-made "local-first" stack with an actual .NET SDK, and the Apache-2.0 licence passes. Reasons not to start with it: beta .NET SDK (0.1.x), an extra service to host in the EU, sync rules need readable source rows to filter by workspace membership (workable with plaintext workspace ids), and it forces a client-side SQLite schema that we would then own. Revisit if the custom sync proves costly. Verify the service LICENSE file and any hosted-only features before relying on it.

### Sync D. Electric
Read-path only and no .NET client found. Not viable.

### Sync E to G. CRDT libraries
- With E2EE the server cannot merge, so CRDT updates would be encrypted blobs appended to a per-note log; clients periodically write an encrypted snapshot to bound growth. This is workable (it is the approach of Ink & Switch's Keyhive/Beelay research, which syncs data the server cannot read; that project is pre-alpha, last push seen 2026-02-28).
- Cost/benefit for this product: notes are single-user at first, tens of KB, and conflicts are rare. A CRDT gives real-time collaboration and clean offline merge of long meeting notes, but it also conflicts with "Markdown text in the database as source of truth" (the CRDT state becomes the source and Markdown a projection), complicates the `%todo` line anchors, search, and export, and the .NET bindings lack verified mobile support. Recommend: do not adopt now; keep `note.content_format` and per-note update log extensibility as a design point only.
- If chosen later: YDotNet (MIT, 0.7.0) has the larger user base and Yjs wire compatibility; LoroCs (MIT) is thinner. Both are native FFI wrappers, so Android/iOS binaries would have to be built by us.

### E2EE crypto libraries
- Use authenticated encryption with a 256-bit key, a versioned envelope, and associated data binding entity id, workspace id and key version, so the server cannot swap ciphertexts between rows.
- Cheapest portable base: BCL AES-256-GCM (random 96-bit nonce is acceptable for per-record keys; nonce reuse risk grows with many writes under one key, so prefer random nonces with key rotation, or XChaCha20-Poly1305 from libsodium which allows random 192-bit nonces). BCL has no Argon2 and no X25519, so libsodium (NSec) or managed Argon2 is needed anyway for passphrase hashing and sharing.
- Recommended pairing (pending spike): NSec for X25519, XChaCha20-Poly1305 and Argon2id; BCL for HKDF/HMAC/RNG. Verify NSec native packaging on Android and iOS before committing. Clients on desktop only (first) are fine either way.

### Key hierarchy (design now, build later)
```
Passphrase --Argon2id--> KEK_pass ─┐
Recovery key (random 256-bit) ─────┼─ wrap ─> User Key (random 256-bit, never leaves clients unwrapped)
(optional device keys)           ──┘            │
                                                ├─ encrypts: identity X25519 private key, personal settings
                                                └─ wraps: Workspace Key(s) for own workspaces
Workspace Key (random 256-bit, versioned) --wrapped per member with member's X25519 public key--> grant row
Item payloads encrypted with the Workspace Key (or a per-item key wrapped by it, as Proton does per node)
```
- Same shape as Bitwarden (organization key wrapped to each member's public key; sources secondary) and Proton Drive (share passphrase encrypted to each member's address key; node keys wrapped by parent). Standard Notes: a master key wraps randomly generated item keys, which are re-wrapped on master key change.
- Removing a member: create new workspace key version, wrap for remaining members, re-encrypt new/changed items under the new version, lazily re-encrypt old items. The removed member keeps anything they already had; state this to users.
- Spec question for this product: the brief says sharing a workspace shares everything beneath it. Decide whether the key scope is "per workspace" or "per share root". Per-workspace keys make moving a todo or note between workspaces require re-encryption; per share root means fewer keys but keys change when a share root is created or moved. This interacts with the nested hierarchy decision (6.3).
- Recovery: user chooses passphrase-only (data lost if forgotten) or recovery key shown once. No server-side escrow in the default design. Enabling E2EE on an existing account means the client re-encrypts every row and bumps revisions, so the change log must handle a bulk rewrite and rows with mixed payload formats.
- Public-key authenticity: a malicious server could substitute a member's public key when a workspace is shared. Mitigations (fingerprint comparison, trust-on-first-use) are later work but the identity key table needs a place for them.
- Megolm (Matrix) and MLS give forward secrecy and efficient large-group changes, suited to chat. For a todo/notes app with small groups, durable shared data that must be readable later, and the need to read old items, they add cost without matching benefit. .NET MLS options are pre-release. Not recommended.

### Crypto-shredding and GDPR erasure
- Delete the data subject's ciphertext and key material (wrapped keys, grants); remaining backups hold only ciphertext whose keys are gone. In a true E2EE mode the server never held plaintext, so backups are already unreadable without the user's keys once the wrapped user key is deleted.
- Before E2EE exists, backups contain plaintext. Options: (1) short backup retention (for example 30 days) documented as "beyond use", with a restore procedure that replays erasures; (2) envelope encryption with a per-user data key held in server-side key management (KMS) from v1, which gives real crypto-shredding of backups and keeps the same envelope format so E2EE later changes only who holds the key. Option 2 costs a key service now; it conflicts with nothing in the E2EE plan.
- Regulator position: I found no EDPB guidance on crypto-shredding; secondary sources cite the UK ICO's "beyond use" approach for backups. Confirm with counsel. Shared workspaces: data a user contributed to someone else's workspace needs a policy (delete, or anonymise authorship); not solved by shredding alone.

### IDs: UUIDv7 in .NET
- `Guid.CreateVersion7()` and `Guid.CreateVersion7(DateTimeOffset)` exist in .NET 9 and later (official docs: "according to RFC 9562"; uses `DateTimeOffset.UtcNow`; rand_a and rand_b random). Fine for client-generated ids, and the timestamp overload helps with imports and tests.
- Caveats: (1) not monotonic within the same millisecond (random sub-fields); do not rely on id order as the sync order, use `change_log.seq`. (2) .NET `Guid` internal and `ToByteArray()` byte order differs from the string form; use `ToByteArray(bigEndian: true)` (official, .NET 8+) when you need RFC byte order, e.g. for binary storage. Third-party claims that CreateVersion7 stores the timestamp in non-RFC byte order are unverified and likely relate to this default little-endian layout. (3) SQL Server compares uniqueidentifier in an unusual order, so UUIDv7 does not give index locality there. PostgreSQL compares uuid bytewise and from version 18 has native `uuidv7()`; confirm Npgsql's Guid mapping in a spike.
- Never put sensitive meaning in ids. The embedded timestamp reveals creation time to the server, which is already visible structure.

## Must do now (design and build into v1)

Labels: BUILD = implement in the walking skeleton; DESIGN = reserve in schema/API, implement later.

| # | Item | Why | Label |
|---|---|---|---|
| 1 | Client-generated UUIDv7 ids for every entity (users, workspaces, todos, notes, tags, categories, links, anchors). Server accepts client ids. | Offline creation without id clashes; stable links | BUILD |
| 2 | Server-assigned `change_log.seq` per entity write, plus a "changes since cursor" pull endpoint (even if v1 clients only poll it) | Gives ordered sync, reminders, widgets, audit; avoids relying on timestamps | BUILD |
| 3 | `revision` integer on every mutable entity; writes send `base_revision`; 409 on mismatch | Optimistic concurrency; conflict detection that works on ciphertext | BUILD |
| 4 | Tombstones: soft delete with `deleted_at` and revision bump; retention and purge job defined | Deletes must sync; GDPR erasure needs a real purge path | BUILD (purge DESIGN) |
| 5 | Idempotent mutations: client mutation id on each write; server de-duplicates | Retries and an outbox for offline later | BUILD (id field), outbox DESIGN |
| 6 | Payload envelope: content stored as `payload`, `payload_format` (plaintext-markdown v1, encrypted vN), `key_id`, `alg`, with associated data fixed as (entity id, workspace id, key version) | Server never interprets content; E2EE switch is a format change, not a schema rewrite | BUILD (columns), crypto DESIGN |
| 7 | Server code treats note and todo text as opaque, with no server-side parsing, rendering or search. Parsing (the `%todo` parser) and the link anchor logic live in a client-side library from day one. | brief 6.2; avoids a later rewrite | BUILD |
| 8 | Keep the link structure outside the text where the server can see it: `todo.source_note_id` and a stable anchor id in the line (for example `^t-8f3a`) | The note-todo link must survive encryption without server parsing; anchor id appears in text, but the reference is plaintext structure | BUILD |
| 9 | Every row has `workspace_id`; the workspace is the access-control and key-scope unit; decide key scope (per workspace vs per share root) before sharing is designed | Key hierarchy and sharing both depend on it; move between scopes implies re-encryption | DESIGN (decision now) |
| 10 | Separate authentication from encryption in the data model: user identity (login) vs key material (`user_key_bundle`: wrapped user key, KDF params, identity public key, recovery wrap). External IdP login cannot supply the encryption secret. | The open "own accounts vs IdP" question must not block E2EE | DESIGN (tables reserved, empty) |
| 11 | Reserve `workspace_key_grant(workspace_id, key_version, user_id, wrapped_key)` and `key_version` on payloads | Sharing and member removal need versioned keys | DESIGN |
| 12 | Client-side local store and index abstraction (repository interface over a local cache), because search must be client-side under E2EE and offline needs it anyway | brief 6.2 | DESIGN (interface), local DB BUILD later |
| 13 | Decide merge policy per field: LWW with field timestamps for structural fields; completion as an idempotent "set completed at time T" operation; whole-blob notes with client-side merge | Prevent surprises at sync time | DESIGN |
| 14 | Do not store derived plaintext on the server that would leak under E2EE: no server-side title copies, search index, tag names, or note excerpts in logs or notifications; logging must never include content | Retrofitting is hard; GDPR minimisation | BUILD (logging rule) |
| 15 | GDPR: choose the erasure strategy for backups (short retention vs per-user data key envelope), and make sure the export function runs on the client when E2EE is on | Backups hold plaintext until E2EE exists | DESIGN (decision now) |
| 16 | Crypto agility: version byte in every envelope and key wrap; KDF parameters stored per user | Algorithms and cost parameters will change | DESIGN |
| 17 | Record what the server sees under the E2EE split and accept the leaks: tree shape and sizes, deadlines, completion times, tag reference ids (reveals grouping), note-todo links, timing and activity patterns, member lists | brief section 4 asked for leaks and blocked features | DESIGN (document) |

Features that E2EE blocks or changes (for the ADR):
- Server-side search or Markdown export: impossible; client only.
- Server-scheduled reminders: the server knows the deadline but not the text, so push payloads must be generic ("A todo is due") or the client decrypts in a notification extension; client-scheduled reminders work as before (open question 7.1).
- Tag name uniqueness and the ambiguous `#jenny` resolution: must be resolved on the client.
- Views that depend only on structure (unannotated todos, completion, deadlines, tree) still work server-side.
- Server-side conflict merging of text: impossible; client merges.

## Licence check

| Item | Licence | Result | Conditions |
|---|---|---|---|
| NSec.Cryptography | MIT (repo page) | Pass | Needs native libsodium (ISC per secondary source; confirm in the libsodium LICENSE file) |
| Sodium.Core | MIT (aggregator, secondary) | Pass | Same native dependency |
| BCL cryptography | MIT (.NET runtime) | Pass | None |
| Konscious Argon2 | MIT (secondary source) | Pass (verify file) | None |
| YDotNet / YDotNet.Native | MIT (repo and NuGet) | Pass | Yrs and Yjs licences should be checked by the license-auditor |
| LoroCs | MIT (NuGet); Loro itself not checked | Pass (verify Loro) | Auditor to check upstream Loro licence |
| Automerge.Windows.CSharp | Not checked | Unknown | Not recommended anyway |
| Dotmim.Sync | MIT (repo); NuGet page shows none | Pass (verify file) | None |
| PowerSync .NET SDK | Apache-2.0 (repo) | Pass | Apache NOTICE obligations |
| PowerSync Service | Apache-2.0 per repo page (my first guess of FSL was not confirmed) | Conditional until LICENSE file read | Auditor to read the file |
| Electric | Not checked | Unknown | Not viable anyway |
| DotnetMls, BouncyCastle | Not checked | Unknown | Not recommended / fallback only |

No copyleft found among the candidates. The final list is for the license-auditor.

## Open risks and unknowns

- Mobile support for libsodium wrappers (NSec, Sodium.Core) on Android and iOS is not confirmed. A one-day spike in `spikes/` should prove X25519, XChaCha20-Poly1305 and Argon2id on Windows, macOS, Linux and Android before the ADR.
- iOS marks AES-GCM and ChaCha20Poly1305 as partial in the official table (supported from .NET 9 on iOS and tvOS 13+; Apple tag size limited to 16 bytes). Acceptable, but check `IsSupported`.
- No CRDT .NET binding found has Android or iOS native binaries; adopting one later means building them ourselves.
- Dotmim.Sync's conflict handling and PowerSync service licence were not confirmed from primary files.
- Guid.CreateVersion7 byte-order claims come from a third-party gist; confirm Npgsql behaviour with the chosen database.
- Key-scope decision (per workspace vs per share root) is entangled with the workspace/todo hierarchy decision.
- Public-key substitution by the server (sharing under E2EE), password change, device revocation, and multi-device key distribution are not designed here.
- Crypto-shredding legal acceptance for backups was not verified against EU regulator guidance.
- An unfamiliar-library risk: nothing here has had an independent security review in this project; plan for an external review before E2EE ships.
- Whether to run envelope encryption with server-held keys from v1 (option 2 in the GDPR section) is a cost/benefit question for the user.

## Sources

- [YDotNet on NuGet](https://www.nuget.org/packages/YDotNet)
- [YDotNet.Native on NuGet](https://www.nuget.org/packages/YDotNet.Native/)
- [y-crdt/ydotnet on GitHub](https://github.com/y-crdt/ydotnet)
- [LoroCs on NuGet](https://www.nuget.org/packages/LoroCs)
- [Loro](https://github.com/loro-dev/loro)
- [Automerge.Windows.CSharp on NuGet](https://www.nuget.org/packages/Automerge.Windows.CSharp)
- [Automerge](https://automerge.org/)
- [Dotmim.Sync.Core on NuGet](https://www.nuget.org/packages/Dotmim.Sync.Core)
- [Dotmim.Sync on GitHub](https://github.com/Mimetis/Dotmim.Sync)
- [PowerSync .NET SDK docs](https://docs.powersync.com/client-sdks/reference/dotnet)
- [powersync-dotnet on GitHub](https://github.com/powersync-ja/powersync-dotnet)
- [powersync-service on GitHub](https://github.com/powersync-ja/powersync-service)
- [Electric (Postgres Sync) docs](https://electric-sql.com/llms.txt)
- [NSec on GitHub](https://github.com/ektrah/nsec)
- [NSec.Cryptography on NuGet](https://www.nuget.org/packages/NSec.Cryptography)
- [Sodium.Core on NuGet](https://www.nuget.org/packages/Sodium.Core/)
- [Konscious.Security.Cryptography.Argon2 on NuGet](https://www.nuget.org/packages/Konscious.Security.Cryptography.Argon2/)
- [.NET cross-platform cryptography](https://learn.microsoft.com/en-us/dotnet/standard/security/cross-platform-cryptography)
- [Guid.CreateVersion7](https://learn.microsoft.com/en-us/dotnet/api/system.guid.createversion7)
- [Guid.ToByteArray](https://learn.microsoft.com/en-us/dotnet/api/system.guid.tobytearray)
- [sdrapkin gist on CreateVersion7 byte order (third-party)](https://gist.github.com/sdrapkin/03b13a9f7ba80afe62c3308b91c943ed)
- [Raymond Chen on GUID sorting](https://devblogs.microsoft.com/oldnewthing/20190426-00/?p=102450)
- [PostgreSQL 18 uuidv7 overview (Neon)](https://neon.com/postgresql/postgresql-18/uuidv7-support)
- [Standard Notes encryption](https://StandardNotes.org/help/security/encryption)
- [Bitwarden security white paper](https://bitwarden.com/help/bitwarden-security-white-paper/)
- [Proton Drive security model](https://proton.me/blog/protondrive-security)
- [Ink & Switch Keyhive](https://www.inkandswitch.com/project/keyhive/)
- [Evolu](https://github.com/evoluhq/evolu)
- [Jazz](https://github.com/garden-co/jazz)
- [DotnetMls on NuGet](https://feed.nuget.org/packages/DotnetMls/)
- [OpenMLS](https://github.com/openmls/openmls)
- [Crypto-shredding for GDPR (secondary)](https://nhimg.org/crypto-shredding-guide)
