# Open questions

In priority order. Resolved items are removed and recorded in an ADR or in `requirements.md`.
Resolved on 2026-12-03: OQ-05 (ADR-0019), OQ-25 (ADR-0020 accepted).
Resolved on 2026-12-02: OQ-01 (ADR-0017), OQ-02 (ADR-0009, ADR-0010), OQ-03 (ADR-0013), OQ-04 (ADR-0014), OQ-06 and OQ-07 (`docs/dependencies.md`), OQ-08 (ADR-0015), OQ-09 (ADR-0018).

| ID | Question | Resolved by | When |
|---|---|---|---|
| OQ-18 | **Windows: manually checked on a real x64 laptop and approved (2026-12-03, needs an app manifest; see editor-spike.md). Linux: checked in a Docker container (X11, software rendering): all thresholds pass, editing works; drag and drop needs Avalonia-level handling (see editor-spike.md).** Still open: a real Linux desktop (Wayland, x64 hardware, shortcuts, IME), and automated numbers on x64 runners. Does CodeMirror in the web view pass NFR-01 and the anchor checks on Linux (WebKitGTK 4.1 via XWayland) and Windows (WebView2)? Are there airspace, focus or shortcut differences from macOS? If Linux fails, fall back to AvaloniaEdit (ADR-0007, ADR-0019). | Early test in the walking skeleton | M2b |
| OQ-23 | Sublists: does an indented `%todo` under another `%todo` line create a child todo (FR-24, FR-73)? What happens when a line is re-indented later? | User | Before the lists milestone |
| OQ-19 | Desktop refresh-token storage: review `ktsu.CredentialCache` (MIT, low maturity) or write thin wrappers over Keychain/DPAPI/libsecret, behind `ITokenStore`. | license-auditor + implementation | M2a |
| OQ-20 | Does `OpenIddict.Client.SystemIntegration` work on Linux (browser launch, redirect)? | Test in M2a | M2a |
| OQ-24 | Workspace delete rules: what happens to its notes, its todos, todos elsewhere linked to its notes, and the default workspace if it's deleted? | User | Before F2 |
| OQ-17 | Shared-workspace erasure: when the owner of a shared workspace deletes their account, transfer, detach or delete? Proposed: transfer if a member accepts, else detach members' items and delete the rest. | User | Before the sharing milestone |
| OQ-10 | Tags in shared workspaces. Proposed direction (D13): private tags plus workspace-shared categories. Ambiguous `#jenny` is resolved on the client (picker). | User | Before the tags milestone |
| OQ-11 | Recurrence semantics. Proposed: both "every" and "after", a series with one open occurrence, deterministic occurrence ids, recurring lists reset their children. | User | Before the recurrence milestone |
| OQ-12 | Reminders: scheduled by the server, the clients, or both? Push text must be generic for encrypted subtrees. | User | Before the reminders milestone |
| OQ-13 | Sorting and filtering in todo views, and whether they are configurable. | User | Before the views milestone |
| OQ-14 | Vim depth: emulation or embedded Neovim with the user's own config. Design for emulation now. | User, later | Before the Vim milestone |
| OQ-15 | Mobile: confirm Avalonia mobile and NSec on Android/iOS (spike). Is the web view supported on iOS? | Spike + user | Before the mobile milestone |
| OQ-21 | SQLCipher for the client cache: the .NET bundle is unmaintained, so choose a maintained build (attribution required). | license-auditor | Before the offline milestone |
| OQ-22 | Legal opinions before a commercial launch: GDPR backup erasure (ADR-0014), WebView2 Runtime redistribution, LGPL obligations if WebKitGTK is ever bundled, and **the Adobe DNG SDK licence compiled into libSkiaSharp on all three OSs** (section 5: commercial distributors "defend, indemnify and hold harmless Adobe"; verified in the binaries 2026-12-08). If unacceptable: a SkiaSharp build with `skia_use_dng_sdk=false` (we don't decode DNG). See docs/dependencies.md, "Bundled native components". | Legal advice | Before launch |
| OQ-25 | Bundled native components under permissive licences that are not on the allow-list (ADR-0025): FreeType (FTL, Linux only; choose FTL, never GPL), libjpeg-turbo (IJG + Zlib), zlib (Zlib), libpng (libpng-2.0), HarfBuzz ("Old MIT"), Adobe DNG SDK (custom; see OQ-22). How do the notices tool and its allow-list treat them, and which credits go into the notices? | User | Slice 2a.2.2c |
| OQ-16 | Legal confirmation of the AGPL interpretation, only if an AGPL component is ever proposed. | Legal advice | Only if needed |
