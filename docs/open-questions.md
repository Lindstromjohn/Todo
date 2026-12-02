# Open questions

In priority order. Resolved items are removed and recorded in an ADR or in `requirements.md`.
Resolved on 2026-12-02: OQ-01 (ADR-0017), OQ-02 (ADR-0009, ADR-0010), OQ-03 (ADR-0013), OQ-04 (ADR-0014), OQ-06 and OQ-07 (`docs/dependencies.md`), OQ-08 (ADR-0015), OQ-09 (ADR-0018).

| ID | Question | Resolved by | When |
|---|---|---|---|
| OQ-05 | Editor choice: the result of the macOS spike, CodeMirror 6 in NativeWebView vs AvaloniaEdit (ADR-0007, thresholds in architecture-options D2). | Spike, then the user | Before M2b |
| OQ-18 | Does the Linux web view use WebKitGTK or WPE? Does the CodeMirror editor pass the NFR-01 thresholds on Linux via XWayland? | Early test in the walking skeleton (ADR-0007) | M2b |
| OQ-19 | Desktop refresh-token storage: review `ktsu.CredentialCache` (MIT, low maturity) or write thin wrappers over Keychain/DPAPI/libsecret, behind `ITokenStore`. | license-auditor + implementation | M2a |
| OQ-20 | Does `OpenIddict.Client.SystemIntegration` work on Linux (browser launch, redirect)? | Test in M2a | M2a |
| OQ-17 | Shared-workspace erasure: when the owner of a shared workspace deletes their account, transfer, detach or delete? Proposed: transfer if a member accepts, else detach members' items and delete the rest. | User | Before the sharing milestone |
| OQ-10 | Tags in shared workspaces. Proposed direction (D13): private tags plus workspace-shared categories. Ambiguous `#jenny` is resolved on the client (picker). | User | Before the tags milestone |
| OQ-11 | Recurrence semantics. Proposed: both "every" and "after", a series with one open occurrence, deterministic occurrence ids, recurring lists reset their children. | User | Before the recurrence milestone |
| OQ-12 | Reminders: scheduled by the server, the clients, or both? Push text must be generic for encrypted subtrees. | User | Before the reminders milestone |
| OQ-13 | Sorting and filtering in todo views, and whether they are configurable. | User | Before the views milestone |
| OQ-14 | Vim depth: emulation or embedded Neovim with the user's own config. Design for emulation now. | User, later | Before the Vim milestone |
| OQ-15 | Mobile: confirm Avalonia mobile and NSec on Android/iOS (spike). Is the web view supported on iOS? | Spike + user | Before the mobile milestone |
| OQ-21 | SQLCipher for the client cache: the .NET bundle is unmaintained, so choose a maintained build (attribution required). | license-auditor | Before the offline milestone |
| OQ-22 | Legal opinions before a commercial launch: GDPR backup erasure (ADR-0014), WebView2 Runtime redistribution, and LGPL obligations if WebKitGTK is ever bundled. | Legal advice | Before launch |
| OQ-16 | Legal confirmation of the AGPL interpretation, only if an AGPL component is ever proposed. | Legal advice | Only if needed |
