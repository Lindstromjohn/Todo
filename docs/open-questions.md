# Open questions

In priority order. Resolved items are removed and recorded in an ADR or in `requirements.md`.

| ID | Question | Resolved by | When |
|---|---|---|---|
| OQ-01 | How do the workspace tree and the todo (list) tree relate? When should something be a sub-workspace and when a parent todo? Can a single list be shared? (brief 6.3) | Options in step 4, user decides | Step 4 |
| OQ-02 | Anchor format in note lines (e.g. `^t-8f3a`), `%todo` command syntax, and parser design (incremental, registry). Behaviour of anchors on cut/paste within and between notes. (brief 6.1, 2.5) | Options in step 4, user decides | Step 4 |
| OQ-03 | Encryption key scope (per workspace or per share root), and the rules for moving items across an encrypted/plain boundary (client-side re-encryption). | Options in step 4, user decides | Step 4 |
| OQ-04 | GDPR erasure from backups: short backup retention, or per-user data keys from v1 (crypto-shredding)? Also needs a legal opinion; no regulator guidance found. | Options in step 4 + legal advice | Step 4 / before launch |
| OQ-05 | Desktop editor and framework: a spike comparing AvaloniaEdit and CodeMirror 6 in Avalonia's NativeWebView (widget on a `%todo` line, hidden anchor, 50 KB note, IME, Linux). | User approves the spike | Step 4 |
| OQ-06 | Research conflict: was Avalonia's NativeWebView made MIT in 11.4 or in 12? Does it support Android? | license-auditor and tech-researcher | Step 4 |
| OQ-07 | Licences still to verify from primary sources: CodeMirror 6, @replit/codemirror-vim, Uno Platform, SQLCipher/SQLitePCLRaw, Flyway, Ory, Logto, OpenIddict, NSec/libsodium. | license-auditor | Step 4 |
| OQ-08 | YAML configuration scope, validation, settings UI, and how config follows the user across devices (brief 6.7). | Options in step 4 | Step 4 |
| OQ-09 | Operational basics in the skeleton: structured logging, health endpoint, migrations (brief 6.6). | Options in step 4 | Step 4 |
| OQ-10 | Tags in shared workspaces: are categories shared, mapped or private? How does an ambiguous `#jenny` resolve? (brief 6.8, §7) | Options in step 4, user decides | Before the tags milestone |
| OQ-11 | Recurrence semantics: fixed schedule or relative to completion? Recurring lists? Which occurrence does a `%todo` line link to? (brief 6.9) | User decides | Before the recurrence milestone |
| OQ-12 | Reminders: scheduled by the server, the clients, or both? Push text must be generic for encrypted subtrees. | User decides | Before the reminders milestone |
| OQ-13 | Sorting and filtering in todo views, and whether they are configurable. | User decides | Before the views milestone |
| OQ-14 | Vim depth: emulation or embedded Neovim with the user's own config? The user is unsure, so design for emulation and keep the Neovim path open in the editor abstraction. | User, later | Before the Vim milestone |
| OQ-15 | Mobile UI framework: confirm Avalonia mobile (or another) once desktop is proven; NSec on Android/iOS needs a spike. | Spike + user | Before the mobile milestone |
| OQ-16 | Legal confirmation of the AGPL interpretation (unmodified separate service) if an AGPL component is ever proposed. | Legal advice | Only if needed |
