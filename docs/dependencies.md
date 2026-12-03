# Dependencies and licence audit

Rule (CLAUDE.md): every dependency must allow building and distributing the product closed source and commercially.
Context (ADR-0001): the server is hosted SaaS only and is **not distributed**. Desktop and mobile clients **are distributed**, closed source. No modified AGPL code may run in the server, and AGPL code is never linked into our code.

Side: **C** = client (distributed), **S** = server (hosted only), **T** = test or build tool (not shipped), **P** = proposed or alternative, not yet adopted.
Verdicts: pass, conditional, fail, exempt, unverified. "Checked" is 2026-12-02. Sources are the repository LICENSE file or the official package page. `docs/research/*` was treated as secondary.

Not legal advice. Items marked "counsel" should be confirmed by a lawyer before a commercial launch.

## Fail, conditional and unverified items (read first)

| # | Item | Verdict | What we must do |
|---|---|---|---|
| 1 | Zitadel v3+ (S, P) | conditional | AGPL-3.0. Run only the unmodified official image as a separate container, talk to it over OIDC/HTTP, never link or patch it. Hosted use only (ADR-0001). Any patch means publishing it under AGPL. Self-hosting later means a full re-audit. Counsel. |
| 2 | Neovim v0.12.7 (C, Later) | conditional | Ship the unmodified official binary as a separate process (never linked). Include Apache-2.0, Vim licence and third-party licence texts. LGPL parts (xdiff 2.1, unibilium 3) need source or written offer for that exact tag. Windows builds may bundle gettext/libiconv, licence unverified. |
| 3 | WebKitGTK (C, Linux) | conditional | LGPL-2.1. Use it dynamically as a system library (distro package, Flatpak runtime). If bundled in an AppImage, ship LGPL text and source offer and keep it replaceable. See detail below. |
| 4 | WebView2 Runtime (C, Windows) | conditional | Proprietary Microsoft licence. Do not bundle our own copy without meeting the EULA terms. Preferred route is to detect it and run Microsoft's Evergreen bootstrapper obtained from Microsoft. See detail below. |
| 5 | JsonSchema.Net 9.7.1 (P) | **fail as proposed** | The NuGet binary carries an "Open Source Maintenance Fee Agreement": a recurring fee for revenue-generating use at US$10,000 or more. Source is MIT. Use NJsonSchema (MIT) instead, or compile from source. |
| 6 | Devlooped.CredentialManager 2.7.0 (P) | **fail as proposed** | Same Open Source Maintenance Fee on the binary. Do not use. |
| 7 | SQLCipher via `SQLitePCLRaw.bundle_e_sqlcipher` (C, Later) | conditional | Licence is fine (BSD-style, attribution). But the bundle is deprecated, unofficial and unmaintained (2.1.11, March 2025), and its native crypto library licence is unverified. Needs an attribution page. Pick a maintained build before adoption. |
| 8 | Avalonia.Controls.WebView 11.3.x | **fail** | Versions 11.3.11 to 11.3.16 require a paid Avalonia Accelerate licence. Use 12.0.0 or later only. |
| 9 | SkiaSharp / HarfBuzzSharp native binaries (C, transitive of Avalonia) | unverified (native parts) | Managed wrappers are MIT. Licences of the bundled native libraries (Skia, FreeType, HarfBuzz, etc.) were not verified because the THIRD-PARTY notice files were not found. Generate a notices file from the shipped binaries. |
| 10 | Secure token storage (desktop) | no library cleared | See the section below. Candidate `ktsu.CredentialCache` is MIT but has low maturity and unverified transitive packages. |
| 11 | CodeMirror transitive tree | pass (npm metadata and lockfile) | All 49 packages in the spike lockfile declare MIT (no other `license` value found). `@codemirror/lint` 6.9.8 and `@codemirror/streamparser` 6.0.0 now checked (MIT, npm registry). LICENSE files not opened for every package. Still run a licence scan on the lockfile in CI. |
| 12 | TypeScript 7.0.2 (T, P) | pass (build-time) | Apache-2.0. Not distributed. Its NOTICE mentions LGPL libraries in generic Microsoft boilerplate, which applies only if we redistribute the compiler, which we do not. Compiled output carries no obligations. |

## Dependency table

| Dependency | Version | Used for | Licence | Verdict | Obligations | Source link | Checked |
|---|---|---|---|---|---|---|---|
| Avalonia (core) | 12.2.1 | C: UI framework (D1) | MIT, Copyright AvaloniaUI OÜ | pass | Keep MIT notice in the third-party notices. | [licence](https://raw.githubusercontent.com/AvaloniaUI/Avalonia/master/licence.md), [NuGet](https://www.nuget.org/packages/Avalonia) | 2026-12-02 |
| Avalonia.Skia | 12.2.1 | C: rendering | MIT | pass | Notice. Depends on SkiaSharp (see below). | [NuGet](https://www.nuget.org/packages/Avalonia.Skia) | 2026-12-02 |
| SkiaSharp and HarfBuzzSharp | SkiaSharp 3.119.4+ (Avalonia.Skia dependency), HarfBuzzSharp 15.0.0.100 shown as latest | C: transitive graphics | MIT (wrappers), Copyright Xamarin and Microsoft | pass (wrappers), unverified (native libs) | MIT notice. Collect notices for native libs bundled in the NativeAssets packages. | [LICENSE](https://raw.githubusercontent.com/mono/SkiaSharp/main/LICENSE.md), [NuGet](https://www.nuget.org/packages/HarfBuzzSharp) | 2026-12-02 |
| Avalonia.BuildServices, Avalonia.Remote.Protocol, MicroCom.Runtime | 12.0.0, 12.2.1, 0.11.7 | C: transitive build and runtime | MIT per NuGet | pass | Notice. BuildServices sends anonymous build telemetry. Opting out reportedly needs a paid licence, so the opt-out env var may not be honoured. Privacy note only, not a licence issue. | [BuildServices](https://www.nuget.org/packages/Avalonia.BuildServices), [MicroCom](https://www.nuget.org/packages/MicroCom.Runtime) | 2026-12-02 |
| Avalonia.Controls.WebView (NativeWebView) | 12.1.2 (spike csproj, nuspec verified MIT 2026-12-03; depends only on Avalonia 12.0.0, plus Avalonia.Android / Avalonia.Browser per TFM). Use 12.x only. | C: hosts CodeMirror (D2) | MIT from **11.4.0 and 12.0.0** | pass | See "NativeWebView resolution" below. Notice. | [repo](https://github.com/AvaloniaUI/Avalonia.Controls.WebView), [NuGet](https://www.nuget.org/packages/Avalonia.Controls.WebView) | 2026-12-02 |
| AvaloniaEdit (package `Avalonia.AvaloniaEdit`) | 12.0.0 | C: editor option B | MIT, Copyright 2017 Eli Arbel | pass | Notice. The old `AvaloniaEdit` package (0.10.12) is deprecated, so reference `Avalonia.AvaloniaEdit`. The upstream AvalonEdit copyright was not verified, so keep any additional notices found in the package. `AvaloniaEdit.TextMate` and its dependencies are not audited. | [LICENSE](https://raw.githubusercontent.com/AvaloniaUI/AvaloniaEdit/master/LICENSE), [NuGet](https://www.nuget.org/packages/Avalonia.AvaloniaEdit) | 2026-12-02 |
| CodeMirror 6: @codemirror/state, view, language, commands, search, autocomplete, lang-markdown, lang-html, lang-css, lang-javascript | state 6.7.6, view 6.44.2, language 6.13.1, commands 6.11.2, search 6.7.3, autocomplete 6.20.4, lang-markdown 6.5.3, lang-html 6.4.12, lang-css 6.3.1, lang-javascript 6.2.5 | C: editor option A (D2) | MIT, Copyright Marijn Haverbeke and others | pass | The built JS bundle is distributed. Minifiers strip comments, so ship an explicit licence file listing every bundled package. | [view LICENSE](https://raw.githubusercontent.com/codemirror/view/main/LICENSE), [npm registry](https://registry.npmjs.org/@codemirror/view/latest) | 2026-12-02 |
| CodeMirror small transitives: crelt, style-mod, w3c-keyname, @marijn/find-cluster-break | 1.0.7, 4.1.5, 2.2.8, 1.0.4 | C | MIT per npm | pass | Same notice file. | [npm](https://registry.npmjs.org/crelt/latest) | 2026-12-02 |
| Lezer: @lezer/common, lr, highlight, markdown, html, css, javascript | 1.5.7, 1.4.13, 1.2.5, 1.8.3, 1.3.13, 1.3.9, 1.5.7 | C: parsers under CodeMirror | MIT per npm metadata. `@lezer/markdown` LICENSE file verified (Copyright 2020 Marijn Haverbeke). | pass | Same notice file. The other six verified from npm metadata only, not repo files. | [lezer markdown LICENSE](https://raw.githubusercontent.com/lezer-parser/markdown/main/LICENSE), [npm](https://registry.npmjs.org/@lezer/common/latest) | 2026-12-02 |
| @replit/codemirror-vim, @replit/codemirror-vim-core | 6.4.0, 0.1.0 | C: Vim mode (FR-63) | MIT (LICENSE file verified; npm says MIT for both) | pass | Notice. Vim-core has no runtime dependencies. | [LICENSE](https://raw.githubusercontent.com/replit/codemirror-vim/master/LICENSE), [npm](https://registry.npmjs.org/@replit/codemirror-vim/latest) | 2026-12-02 |
| esbuild (and 26 `@esbuild/<platform>` binary packages) | 0.28.2 (spike lockfile, devDependency) | **T: build-time bundler/minifier only. Not distributed.** Only its output bundle ships. | MIT, Copyright 2020 Evan Wallace | pass (not shipped) | None for the tool. Its output contains no esbuild runtime beyond tiny helpers, so no esbuild notice is needed. The bundled npm packages still need their notices (see CodeMirror rows). | [LICENSE.md](https://raw.githubusercontent.com/evanw/esbuild/main/LICENSE.md), [npm](https://registry.npmjs.org/esbuild/0.28.2) | 2026-12-03 |
| @codemirror/lint, @codemirror/streamparser | 6.9.8, 6.0.0 (transitives of lang-markdown/lang-html etc. in lockfile) | C: only if tree-shaken into bundle | MIT per npm | pass | Same notice file. Lint's runtime deps: crelt, view, state. Streamparser has none. | [lint](https://registry.npmjs.org/@codemirror/lint/6.9.8), [streamparser](https://registry.npmjs.org/@codemirror/streamparser/6.0.0) | 2026-12-03 |
| Spike lockfile, remaining transitives | @codemirror/lang-css 6.3.1, lang-html 6.4.12, lang-javascript 6.2.5, autocomplete 6.20.4 (as lockfile transitives), @lezer/common 1.5.7, css 1.3.9, html 1.3.13, javascript 1.5.7, lr 1.4.13, markdown 1.8.3, @marijn/find-cluster-break 1.0.4, crelt 1.0.7, style-mod 4.1.5, w3c-keyname 2.2.8 | C | MIT (lockfile `license` fields, npm) | pass | Same notice file. | [lockfile](spikes/editor/EditorSpike/web/package-lock.json) | 2026-12-03 |
| @codemirror/commands, language, lang-markdown, state, view, @lezer/highlight | 6.11.2, 6.13.1, 6.5.3, 6.7.6, 6.44.2, 1.2.5 | C: exact spike versions (ADR-0019) | MIT | pass | See CodeMirror row above. | [view LICENSE](https://raw.githubusercontent.com/codemirror/view/main/LICENSE) | 2026-12-03 |
| @codemirror/autocomplete | 6.20.4 (latest) | C, planned: `%` command and tag completion | MIT | pass | Same notice file. Deps all already audited. | [npm](https://registry.npmjs.org/@codemirror/autocomplete/latest) | 2026-12-03 |
| @replit/codemirror-vim | 6.4.0 (latest), core 0.1.0 | C, planned (FR-63) | MIT | pass | Same notice file. Peers: view, state, search, commands, language. | [npm](https://registry.npmjs.org/@replit/codemirror-vim/latest) | 2026-12-03 |
| TypeScript (npm `typescript`, native Go compiler plus 20 `@typescript/typescript-<platform>` packages) | 7.0.2 (latest) | T: type-check and compile editor package. Not distributed. | Apache-2.0 (npm for the main and platform packages) | pass (not shipped) | None while build-time only. If its output is minified/bundled, no TypeScript runtime is included (use `importHelpers` off or inline helpers). | [npm](https://registry.npmjs.org/typescript/latest), [NOTICE](https://raw.githubusercontent.com/microsoft/typescript-go/main/NOTICE.txt) | 2026-12-03 |
| node:test (built into Node.js) | Node version we pin (stable since v20) | T: JS unit tests. **Recommended.** | MIT-style Node.js licence, Copyright Node.js contributors | pass (not shipped) | None. Zero extra packages. | [docs](https://nodejs.org/api/test.html), [LICENSE](https://raw.githubusercontent.com/nodejs/node/main/LICENSE) | 2026-12-03 |
| Vitest | 5.1.2 (latest) | T: alternative JS test runner (not recommended) | MIT, Copyright VoidZero Inc. and contributors | pass (not shipped), transitives unverified | Requires peer `vite` (6.4/7/8) plus 13 direct deps (chai, tinybench, tinyglobby, picomatch, etc.). None audited. | [LICENSE](https://raw.githubusercontent.com/vitest-dev/vitest/main/LICENSE), [npm](https://registry.npmjs.org/vitest/latest) | 2026-12-03 |
| Uno Platform (Uno.WinUI) | 7.0.65 | P: option B, not recommended | Apache-2.0 | pass (if adopted) | Include licence text and any NOTICE, mark changes. Uno's own transitive tree not audited because it is not adopted. | [License.md](https://github.com/unoplatform/uno/blob/master/License.md), [NuGet](https://www.nuget.org/packages/Uno.WinUI) | 2026-12-02 |
| .NET MAUI (Microsoft.Maui.Controls) | 11.0.10 on NuGet. MAUI 11 targets .NET 11 and would not fit a .NET 10 LTS baseline. | P: option C, mobile | MIT | pass (if adopted) | Notice. | [LICENSE.txt](https://github.com/dotnet/maui/blob/main/LICENSE.txt), [NuGet](https://www.nuget.org/packages/Microsoft.Maui.Controls) | 2026-12-02 |
| Neovim | v0.12.7 (2026-12-01) | C, Later: embedded Vim (D2 option C) | Apache-2.0, except Vim-licensed parts and external libs | conditional | See "Neovim conditions" below. | [LICENSE.txt](https://raw.githubusercontent.com/neovim/neovim/master/LICENSE.txt) | 2026-12-02 |
| Vim licence (parts of Neovim) | n/a | C: runtime files and contributed code | Vim licence | conditional | Unmodified distribution only needs the licence text. Modifying Vim-licensed code triggers clause II (see below). | [Vim LICENSE](https://raw.githubusercontent.com/vim/vim/master/LICENSE) | 2026-12-02 |
| PostgreSQL | 18 | S: database | PostgreSQL Licence (BSD/MIT-like) | pass | Not distributed, so no obligations. If we ever ship the image, keep the copyright notice and the two disclaimer paragraphs. | [licence](https://www.postgresql.org/about/licence/) | 2026-12-02 |
| Npgsql | 10.x for EF Core 10 (11.0.0 is latest and pairs with EF 11) | S: ADO.NET driver | PostgreSQL Licence, Copyright 2002-2026 Npgsql | pass | Not distributed. If later used in a client, include the notice. | [LICENSE](https://raw.githubusercontent.com/npgsql/npgsql/main/LICENSE), [NuGet](https://www.nuget.org/packages/Npgsql) | 2026-12-02 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.1 (needs EF Core >= 10.0.4) | S: EF provider | PostgreSQL Licence (BSD-style; repo copyright 2002-2021) | pass | Same. | [LICENSE](https://raw.githubusercontent.com/npgsql/efcore.pg/main/LICENSE), [NuGet 10.0.1](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL/10.0.1) | 2026-12-02 |
| EF Core | 10.0.x | S: ORM, migrations | MIT | pass | Not distributed. Notice if used in a client SQLite cache. | [NuGet 10.0.0](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore/10.0.0) | 2026-12-02 |
| ASP.NET Core Identity (Microsoft.AspNetCore.Identity.EntityFrameworkCore) | 10.0.0 | S: user store | MIT | pass | Not distributed. | [NuGet 10.0.0](https://www.nuget.org/packages/Microsoft.AspNetCore.Identity.EntityFrameworkCore/10.0.0) | 2026-12-02 |
| OpenIddict (server, `OpenIddict.AspNetCore`) | 7.10.0 | S: embedded OIDC server (ADR-0002) | Apache-2.0 | pass | Not distributed. If ever distributed: ship the licence and mark changes. Its transitive packages were not audited individually. | [LICENSE](https://raw.githubusercontent.com/openiddict/openiddict-core/dev/LICENSE.md), [NuGet](https://www.nuget.org/packages/OpenIddict.AspNetCore) | 2026-12-02 |
| Duende.IdentityModel.OidcClient | 7.1.1 | C: OIDC client (D6) | Apache-2.0 (NuGet and repo LICENSE) | pass | Ship licence text and any NOTICE. This is the FOSS library only. **Duende IdentityServer is commercial and is not used.** Depends on Duende.IdentityModel (not individually checked) and Microsoft.Extensions.Logging.Abstractions (MIT). | [LICENSE](https://raw.githubusercontent.com/DuendeSoftware/foss/main/LICENSE), [NuGet](https://www.nuget.org/packages/Duende.IdentityModel.OidcClient) | 2026-12-02 |
| OpenIddict.Client and OpenIddict.Client.SystemIntegration | 7.10.0 | P: alternative OIDC client for desktop | Apache-2.0 | pass | Same as OpenIddict. See "OIDC client choice" below. | [NuGet](https://www.nuget.org/packages/OpenIddict.Client.SystemIntegration) | 2026-12-02 |
| Microsoft.Data.Sqlite (+ .Core) | 10.0.0 and 11.0.0 both MIT | C, Later: local cache | MIT | pass | Notice. Native SQLite comes from the chosen bundle. | [NuGet](https://www.nuget.org/packages/Microsoft.Data.Sqlite.Core) | 2026-12-02 |
| SQLitePCLRaw.core and bundle_e_sqlite3 | 3.0.5 | C, Later: SQLite binding and native lib | Apache-2.0 (repo LICENSE.TXT), SQLite itself is public domain | pass | Ship the Apache-2.0 text. SQLite needs no notice. | [LICENSE](https://api.github.com/repos/ericsink/SQLitePCL.raw/license), [SQLite](https://www.sqlite.org/copyright.html) | 2026-12-02 |
| SQLitePCLRaw.bundle_e_sqlcipher / lib.e_sqlcipher | 2.1.11 (deprecated, last updated 2025-03) | C, Later: encrypted local cache | Apache-2.0 wrapper. Native SQLCipher is BSD-style (Zetetic). | conditional | See "SQLCipher conditions" below. Note this bundle is on the 2.x line while Microsoft.Data.Sqlite.Core 11 depends on SQLitePCLRaw.core 3.x. Compatibility was not verified. | [NuGet](https://www.nuget.org/packages/SQLitePCLRaw.bundle_e_sqlcipher), [lib](https://www.nuget.org/packages/SQLitePCLRaw.lib.e_sqlcipher) | 2026-12-02 |
| SQLCipher Community Edition | current master (Copyright 2008-2026 Zetetic) | C, Later: encrypted SQLite | BSD-3-clause style | pass (attribution) | See below. | [LICENSE.md](https://raw.githubusercontent.com/sqlcipher/sqlcipher/master/LICENSE.md), [Zetetic terms](https://www.zetetic.net/sqlcipher/open-source/) | 2026-12-02 |
| NSec.Cryptography | 26.4.0 | C, Later: E2EE crypto (D8) | MIT, Copyright 2026 Klaus Hartke | pass | Notice. Targets net9.0+. Native libsodium for Android and iOS arm64 only per NuGet (not all platforms tested). | [LICENSE](https://raw.githubusercontent.com/ektrah/nsec/master/LICENSE), [NuGet](https://www.nuget.org/packages/NSec.Cryptography) | 2026-12-02 |
| libsodium (NuGet `libsodium` and the C library) | 1.0.22 | C, Later: native crypto under NSec | ISC, Copyright 2013-2026 Frank Denis | pass | Reproduce the ISC notice. Per-file exceptions inside the repo were not enumerated. | [LICENSE](https://raw.githubusercontent.com/jedisct1/libsodium/master/LICENSE), [NuGet](https://www.nuget.org/packages/libsodium) | 2026-12-02 |
| YamlDotNet | 18.1.0 | C (and S): YAML settings view (D9) | MIT, Copyright Antoine Aubry and contributors | pass | Notice. | [LICENSE](https://raw.githubusercontent.com/aaubry/YamlDotNet/master/LICENSE.txt), [NuGet](https://www.nuget.org/packages/YamlDotNet) | 2026-12-02 |
| NJsonSchema | 11.6.2 | C/S: JSON Schema validation for settings (D9) | MIT (NuGet) | pass | Notice. Depends on Namotion.Reflection 3.5.1 (MIT per NuGet) and Newtonsoft.Json (MIT, not re-verified here). | [NuGet](https://www.nuget.org/packages/NJsonSchema), [Namotion](https://www.nuget.org/packages/Namotion.Reflection) | 2026-12-02 |
| JsonSchema.Net | 9.7.1 | P: alternative validator | Source: MIT (.NET Foundation and contributors). NuGet binary: Open Source Maintenance Fee Agreement. | **fail** as a binary dependency | Do not use the NuGet binary. Fee applies to revenue-generating users at US$10,000 or more. | [repo LICENSE](https://raw.githubusercontent.com/json-everything/json-everything/master/LICENSE), [NuGet licence](https://www.nuget.org/packages/JsonSchema.Net/9.7.1/License) | 2026-12-02 |
| NetArchTest.Rules | 1.3.2 | T: architecture tests (D10) | MIT (repo LICENSE). NuGet metadata states no licence. | pass (not shipped) | Test project only. The package has not been updated since May 2021, which is a maintenance risk. Its transitive Mono.Cecil was not verified. | [GitHub licence](https://api.github.com/repos/BenMorris/NetArchTest/license), [NuGet](https://www.nuget.org/packages/NetArchTest.Rules) | 2026-12-02 |
| TngTech.ArchUnitNET | 0.13.5 | T: architecture tests (D10) | Apache-2.0 | pass (not shipped) | Test project only. Dependencies CycleDetection 2.0.0 (MIT per NuGet), JetBrains.Annotations, Mono.Cecil and Newtonsoft.Json not individually verified. | [GitHub licence](https://api.github.com/repos/TNG/ArchUnitNET/license), [NuGet](https://www.nuget.org/packages/TngTech.ArchUnitNET) | 2026-12-02 |
| Dotmim.Sync | 1.3.0 (2025-03) | P: sync option B (not recommended) | MIT (repo). NuGet metadata states no licence. | pass (if adopted) | Notice. Technical blocker (plaintext rows vs E2EE) is separate from licensing. | [GitHub licence](https://api.github.com/repos/Mimetis/Dotmim.Sync/license), [NuGet](https://www.nuget.org/packages/Dotmim.Sync.Core) | 2026-12-02 |
| YDotNet | 0.7.0 | P: CRDT option C (not recommended) | MIT (repo LICENSE, Copyright 2023 Lucas Viana; NuGet MIT) | pass (wrapper), unverified (native) | `YDotNet.Native.*` packages not audited. | [LICENSE](https://raw.githubusercontent.com/y-crdt/ydotnet/main/LICENSE), [NuGet](https://www.nuget.org/packages/YDotNet) | 2026-12-02 |
| Yrs (y-crdt) | 0.28.2 | P: native CRDT engine | MIT, Copyright Sypytkowski and Jahns | pass (crate), unverified (Rust transitives) | If adopted, audit the Rust dependency tree (thiserror, serde, dashmap, etc.) with `cargo-deny`. | [LICENSE](https://raw.githubusercontent.com/y-crdt/y-crdt/main/LICENSE), [Cargo.toml](https://raw.githubusercontent.com/y-crdt/y-crdt/main/yrs/Cargo.toml) | 2026-12-02 |
| Keycloak | 26.8.2 | P: IdP alternative (S) | Apache-2.0 | pass | Separate service, hosted only. If ever distributed, ship licence and NOTICE. Its large Java dependency tree is not audited. | [LICENSE.txt](https://raw.githubusercontent.com/keycloak/keycloak/main/LICENSE.txt) | 2026-12-02 |
| Zitadel | v4.21.0 (AGPL applies from v3) | P: IdP alternative (S) | AGPL-3.0-only by default. Exceptions: `proto/` and `apps/docs/` Apache-2.0. `apps/login/`, `packages/zitadel-client/`, `packages/zitadel-proto/` MIT. | conditional | See below. | [LICENSING.md](https://raw.githubusercontent.com/zitadel/zitadel/main/LICENSING.md), [LICENSE](https://raw.githubusercontent.com/zitadel/zitadel/main/LICENSE), [vendor FAQ](https://help.zitadel.com/zitadel-licensing-faqs) | 2026-12-02 |
| Microsoft WebView2 SDK (Microsoft.Web.WebView2) | 1.0.4370.26 | P: only if we call WebView2 directly. NativeWebView's NuGet page lists no dependency on it. | BSD-3-style "License file" (Copyright Microsoft). Redistribution of binary needs the notice. | pass (SDK) | Notice if shipped. | [licence](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4370.26/License) | 2026-12-02 |
| WebView2 Runtime | Evergreen | C, Windows: NativeWebView backend | Microsoft proprietary EULA | conditional | See below. | [EULA](https://developer.microsoft.com/microsoft-edge/api/eula/webview2), [distribution docs](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution) | 2026-12-02 |
| WebKitGTK | 2.54/2.55 (current) | C, Linux: NativeWebView backend | LGPL-2.1 and BSD per the project | conditional | See below. | [webkitgtk.org](https://webkitgtk.org/), [WebKit LGPL-2.1 file](https://raw.githubusercontent.com/WebKit/WebKit/main/Source/WebCore/LICENSE-LGPL-2.1) | 2026-12-02 |
| ktsu.CredentialCache | 1.4.1 | P: secure token storage | MIT (LICENSE.md, Copyright ktsu-dev contributors) | unverified (transitives) | See "Token storage" below. | [LICENSE](https://raw.githubusercontent.com/ktsu-dev/CredentialCache/main/LICENSE.md), [NuGet](https://www.nuget.org/packages/ktsu.CredentialCache) | 2026-12-02 |
| Devlooped.CredentialManager | 2.7.0 | P: secure token storage | Source MIT. Binary under Open Source Maintenance Fee Agreement. | **fail** as a binary dependency | Do not use. | [NuGet licence](https://www.nuget.org/packages/Devlooped.CredentialManager/2.7.0/License) | 2026-12-02 |

## Detail on conditional items

### NativeWebView resolution (MIT since 11.4 or 12? Android?)

- **Answer: both.** The GitHub releases for `AvaloniaUI/Avalonia.Controls.WebView` show 11.4.0 and 12.0.0 published on the same day, 2026-03-20. Both release notes say "WebView is now FOSS under MIT license". The NuGet pages for 11.4.0 and 12.0.0 show MIT. The repository has a public MIT LICENSE file.
- **The blog post** (2026-03-11) only says it "will land in an upcoming Avalonia 12 pre-release", which was written before release. It does not mention 11.4. The research note "MIT since 11.4" is correct, and "open source in 12" is also correct.
- **Do not use 11.3.x.** The NuGet page for 11.3.16 says it "requires Avalonia Accelerate license", is deprecated as legacy, and tells users to move to 11.4.0 or 12.0.0.
- **We use Avalonia 12**, whose WebView package requires Avalonia >= 12.0.0, so pin `Avalonia.Controls.WebView` >= 12.0.0.
- **Android:** the package ships a `net10.0-android36.0` asset, and the Avalonia docs support table marks `NativeWebView` as supported on Android. Printing is not implemented there. So Android is supported by the package.
- **iOS:** the package ships no iOS-specific asset (NuGet lists iOS only as computed compatibility). The docs page I read did not show an iOS row. The repo release notes mention WKWebView fixes. iOS support is **unverified** for the package.
- **Linux:** 11.4.0 notes mention a WPE WebView backend. The NuGet description says WebKitGTK. Which one is used, and what the user must install, needs the spike.
- **Different package:** a NuGet package named `NativeWebView` (owner wieslawsoltes) is an unrelated third-party package under MIT. Do not confuse it with Avalonia's.
- Other Avalonia Accelerate components remain commercial. We do not use them.

### Neovim conditions (client, Later, desktop only)

- **Licence map** (from Neovim's LICENSE.txt): Apache-2.0 for most code. Parts contributed under the Vim licence stay under it. External libraries keep their licences: MIT (Lua, LuaJIT, tree-sitter, libvterm, libtermkey and others), Apache-2.0 (Luv), Node.js licence (libuv), **LGPL-2.1 (xdiff)** and **LGPL-3 (unibilium, marked deprecated)**. gettext and libiconv are listed without a licence statement.
- **Compliance steps if we ship it:**
  1. Ship the **unmodified** official release binary (v0.12.7 assets exist for Windows, macOS, Linux). Run it as a **separate process** over msgpack-RPC. Never link it into our code.
  2. Include the full Apache-2.0 text, the Vim licence text and the third-party licence list in the installer and the About screen.
  3. LGPL parts: include the LGPL texts. Provide the corresponding source for xdiff and unibilium, in practice a link to the Neovim source tag plus a written offer, and let users replace the binary. Because Neovim is a separate program and we add no code to it, our own code is not affected.
  4. If we **modify** Neovim, the Vim licence clause II applies to Vim-licensed parts: keep the licence text, add a `:version` and intro-screen message that it is modified, keep contact info, and either send the changes to the Vim maintainer or ship the source. Avoid modification.
  5. Windows builds: confirm whether gettext or libiconv DLLs are bundled and under which licence before shipping. **Unverified.**
- **Why it passes the rule:** nothing in it forces our code open when used this way.

### WebKitGTK (Linux packaging)

- **Licence:** LGPL-2.1 for WebCore and WebKit (file verified in the WebKit repo), BSD for some parts, per webkitgtk.org. Our app loads it at runtime through Avalonia's native bindings, so it is dynamic use.

| Packaging | Our obligation |
|---|---|
| Distro package (deb, rpm) declaring a dependency on `libwebkit2gtk` | None beyond our own notices. We do not distribute WebKitGTK. |
| Flatpak using a runtime that provides WebKitGTK (for example the GNOME platform) | Same. The runtime is distributed by the Flatpak runtime maintainers. Confirm that the chosen runtime actually includes it. |
| AppImage or tarball that **bundles** `libwebkit2gtk` | We are distributing LGPL code. Ship the LGPL-2.1 text and copyright notices. Provide the corresponding source for the exact WebKitGTK version, or a written offer valid for three years. Keep the library a separate shared object that users can replace (an extractable AppImage satisfies this). Our EULA must not forbid modification for debugging or reverse engineering for that purpose. Also repeat this for every LGPL or GPL library bundled alongside it, which needs its own audit. |

Recommendation: do not bundle. Use distro packages and Flatpak. Counsel should review before an AppImage ships.

### WebView2 Runtime (Windows)

- **SDK vs Runtime:** the SDK (NuGet) is BSD-3-style. The Runtime is covered by a **proprietary Microsoft EULA**.
- **EULA terms (summarized from the EULA page):** you may copy and distribute the object code and let your distributors do so. Conditions: you add significant primary functionality, require end users to accept terms that protect Microsoft at least as much, obtain the code **directly from Microsoft**, and **indemnify Microsoft** for claims arising from your application (except claims based only on unmodified distributable code). You may not provide Microsoft download sites to third parties or offer the software standalone. The EULA never lists which files are "distributable code", so whether the Runtime installer qualifies is ambiguous. **Counsel.**
- **Practical route (recommended):** do not embed the Runtime. Detect it (registry key or API). It is part of Windows 11. If missing, run Microsoft's Evergreen bootstrapper downloaded from Microsoft's link at install time, or direct the user to Microsoft's page. This is the route documented by Microsoft.
- **Avoid Fixed Version** (over 250 MB, shipped by us), because it brings the redistribution and indemnity terms into play.
- **Not a blocker:** no copyleft, no fee.

### SQLCipher conditions

- The Community Edition licence is BSD-style. Conditions: reproduce the copyright notice (Copyright 2008-2026 ZETETIC LLC), licence conditions and disclaimer **in the application and documentation** where users can see them (About screen, licences page or NOTICE file). Do not use Zetetic's name to endorse. A fork must not use "SQLCipher" as its primary product name.
- **Open concerns:**
  - `SQLitePCLRaw.bundle_e_sqlcipher` 2.1.11 is "unofficial and unsupported" and deprecated. Security fixes in SQLCipher will not arrive through it. Official builds come from Zetetic (commercial or build-your-own).
  - The crypto provider linked into the native lib (OpenSSL or other) and its licence are **unverified**. Check before shipping.
  - The same note about the 2.x versus 3.x SQLitePCLRaw mismatch applies.
- Mark SQLCipher "Later" in the plan, and decide on a maintained build then.

### Zitadel (server, alternative IdP)

- **Facts:** default licence AGPL-3.0-only from v3 (v4.21.0 is current). Only listed directories are Apache-2.0 or MIT. The vendor FAQ says unmodified distributions are generally permissible, that HTTP-based API communication likely indicates separate applications, and that modified versions must be AGPL. That is the vendor's view and not legal advice.
- **Under ADR-0001 it is acceptable only if:** (a) we run the unmodified official image as its own container, (b) we do not patch or fork it, (c) our code talks to it only over OIDC/HTTP and does not link it or copy its code, (d) the server stays hosted-only. We may use the MIT or Apache-2.0 client and proto packages in our own code.
- **If we modify it:** AGPL section 13 would require offering the modified source to users, which breaks the ADR rule. Use the commercial licence or pick another IdP.
- **ADR-0002 already chose OpenIddict (Apache-2.0)**, so Zitadel is only a fallback. Keycloak (Apache-2.0) is the cleaner fallback.

### OIDC client choice for desktop

| | Duende.IdentityModel.OidcClient 7.1.1 | OpenIddict.Client.SystemIntegration 7.10.0 |
|---|---|---|
| Licence | Apache-2.0 | Apache-2.0 |
| Desktop support | Library only. We implement the loopback or custom-scheme browser step ourselves. | Packages for Windows, macOS, Mac Catalyst, Android, iOS targets. It handles browser launch and redirect activation (for example custom protocol or named pipe). Its Linux behaviour is **unverified**. |
| Fit | Works with any OIDC server | Natural pairing with the OpenIddict server. Also works with any standards-compliant server. |
| Extra deps | Duende.IdentityModel | OpenIddict.Client, Microsoft.Extensions.Hosting.Abstractions, Xamarin.AndroidX.Browser (Android; licence unverified) |

Both pass the rule. The choice is technical. Take a short spike on Linux and Windows before deciding. Neither ships under a fee or a commercial licence. The SystemIntegration package does not store tokens.

### Token storage (desktop)

No library is cleared yet.

| Option | Licence verdict | Notes |
|---|---|---|
| `Devlooped.CredentialManager` 2.7.0 | **fail** (maintenance fee on binary) | Wraps Git Credential Manager. Do not use. |
| `ktsu.CredentialCache` 1.4.1 | MIT verified, transitives unverified | Windows Credential Manager, macOS Keychain, Linux libsecret (needs a running Secret Service). 51K total downloads, maintainer-small. Needs a maturity and security review. |
| `GnomeStack.Secrets.OperatingSystem`, `Latchkey`, `Darkspyre.SecureStore` | unverified | MIT per search snippets only. Not opened. |
| Thin in-house wrapper over OS APIs (DPAPI via .NET `ProtectedData`, Keychain, libsecret) | exempt from third-party licence risk | More code (NFR-05 trade-off). Libsecret is LGPL but used as a system library through the user's desktop. Not bundled, so no obligation beyond our notices. |

Recommendation: wrap the choice behind an `ITokenStore` interface. Start with `ktsu.CredentialCache` only after a review of its transitive packages, or write the thin wrapper. Do not use anything with a maintenance-fee agreement.

## Transitive coverage notes

- **CodeMirror and Lezer:** every package in the spike lockfile (49) and in the chains of `@codemirror/autocomplete` and `@replit/codemirror-vim` is MIT per metadata. Note: Avalonia.AvaloniaEdit 12.0.0 depends only on Avalonia 12.0.0 (nuspec, MIT). Avalonia.Desktop and Avalonia.Themes.Fluent 12.2.1 (in the spike csproj) remain not audited. The CI licence scan must cover the full lockfile.
- **Avalonia:** `Avalonia.Desktop`, `Avalonia.Themes.Fluent` and any bundled fonts (for example Inter, normally SIL OFL 1.1, requiring a notice) were not named in the docs and not audited.
- **Not audited because not adopted:** Uno's tree, MAUI's tree, Keycloak's tree, Yrs Rust crates.
- **Process rule:** add a CI step that generates a third-party notices file for the client (NuGet and npm) and fails on unknown or non-permissive licences, and on any package whose licence references a maintenance fee.
