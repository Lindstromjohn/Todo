# Which tool(s) should implement the CI licence gate and THIRD-PARTY-NOTICES generation?
Date researched: 2026-12-08

Scope: NFR-15 and plan slice 2a.2.2. Local repo facts were read from `CLAUDE.md`, `docs/dependencies.md`, `.github/workflows/ci.yml`, `Directory.Packages.props` and the committed lock files. All tool facts were checked on 2026-12-08 against GitHub, NuGet, the npm registry and vendor docs (links under Sources).

**Limit of this research:** I had no shell, so I did not run any tool against the repo. Behaviour that the docs do not state is marked "unverified". The first thing the gate slice should do is a 30-minute run of the recommended tool against the Desktop and Server projects.

## Summary and recommendation

No single off-the-shelf tool does all of NFR-15. The best NuGet gate is **sensslen/nuget-license** (Apache-2.0, active, v4.0.19 of 2026-11-16, targets .NET 11). It reads `obj/project.assets.json` after the existing locked restore, takes the global NuGet packages folder before the network, supports an allow-list of SPDX ids, per-package overrides keyed by id and exact version, and file-licence mappings, and emits JSON. It does **not** emit licence texts or a notices file, and it has no deny-list by package id. So the recommendation is: **nuget-license for the gate, plus one small in-house C# file-based app (about 200 to 300 lines) that consumes its JSON, applies a tiny deny-list (FluentAssertions 8+, JsonSchema.Net, Devlooped.CredentialManager, Avalonia.Controls.WebView 11.3.x), and composes `THIRD-PARTY-NOTICES` from a committed, reviewed licence-text store and a manual supplements file for native libraries.** For npm (slice 2b.3) the same in-house app can read `package-lock.json` plus `node_modules` licence files; the existing npm tools are either deprecated or very young. **Runner-up:** a fully in-house C# tool for both ecosystems (about 400 to 500 lines, zero external tool dependency). GitHub's dependency-review-action is not suitable as the gate (see below).

## Comparison table

Legend: "yes" = documented, "no" = documented absent, "unv." = not stated in docs read, not tested.

| | nuget-license (sensslen) | dotnet-project-licenses (tomchavakis) | CycloneDX .NET + evaluator | dependency-review-action | Trivy (also Syft) | ORT | In-house C# tool |
|---|---|---|---|---|---|---|---|
| Ecosystems | NuGet only | NuGet only | NuGet only (npm has a separate tool) | Any in GitHub dependency graph | NuGet + npm and more | NuGet + npm and more | Whatever we write (NuGet + npm) |
| Own licence | Apache-2.0 | unv. (NuGet page silent; repo not read) | Apache-2.0 | MIT | Apache-2.0 (Syft Apache-2.0) | Apache-2.0 | Ours |
| Latest release (date) | 4.0.19 (2026-11-16); commits through 2026-12-02 | NuGet 2.7.1 (2023-03); GitHub v2.7.2 (2025-02-28); last commit 2025-09 (a bot bump) | 6.3.2 (2026-11-20) | v5.0.1 (2026-11-17) | Trivy 0.77.0 (2026-12-01); Syft 1.57.2 (2026-11-16) | 100.0.0 (2026-12-03) | n/a |
| Maintenance | Active, weekly dependency bumps, ~178 stars, 2.8M downloads | Low; targets old TFMs (net5/core3.1 compatible per NuGet) | Active, 301 stars, 13M downloads | Active (GitHub) | Very active | Very active | Ours |
| Reads lock files / restore output | `project.assets.json` (needs prior restore); CPM works because assets.json is post-resolution; `.sln`/`.csproj` input, multiple inputs via JSON | `.csproj`/`.sln` (restores itself?) unv. | Project/sln/assets, no lock-file mention | NuGet: manifests `.csproj` etc.; **no NuGet lock file, no static transitives** | `packages.lock.json`, `*.deps.json`, `Directory.Packages.props` (no transitives from the latter) | unv. for NuGet (docs silent on assets/lock) | `packages.lock.json` (has `resolved`, `contentHash`, Direct/Transitive type) |
| Transitive deps | Yes (`-t`) | Yes (flag) | Yes | Only if submitted by dependency submission API | Yes from lock file | Yes (but "no floating ranges, no TFM" limitation) | Yes |
| Shipped vs not shipped | Run per project (`-i`), `-exclude-projects`, `--exclude-publish-false` | Per project | `-t` skips test projects | Scope filter (runtime/development) only if ecosystem reports scope | Per scan path | Per project config | Per project; trivial |
| Allow-list | Yes (`-a`, JSON file or `;` list; SPDX expressions allowed) | Yes (allowed types file) | No (SBOM only; needs another evaluator) | Yes (`allow-licenses`, SPDX ids) | Category classifier (forbidden/restricted/...) not a plain allow-list; config can move licences between categories | Yes (Kotlin evaluator rules, licence classifications) | Yes |
| Deny by package id | No (`-ignore` skips validation, the opposite) | No | No | `allow-dependencies-licenses` is an exemption list, not a deny list | No | Yes (rules) | Yes |
| Per-package override for file-only licence | Yes: `-override` (Id + exact Version, `License` replaces; also Copyright, LicenseUrl) and `-file-mapping` (licence file path to SPDX id) | Mappings (unv. details) | n/a | `allow-dependencies-licenses` (purl) | `--ignored-licenses`; file-only licence is UNKNOWN (expression field only) | Resolutions / curations | Yes (our own file) |
| Unknown licence fails? | Packages with no determinable licence are reported as validation errors (documented only through the `ValidationErrors` field; exit code not documented, unv.) | unv. | n/a | **No: "we will inform you, but the action won't fail"** | Reported as UNKNOWN severity; fail via `--exit-code` + severity (unv. for licences) | Rule-driven | Yes, by design |
| Weak copyleft must not pass silently | Yes if absent from allow-list | Same | n/a | Same | Classified "reciprocal/restricted"; severity-based | Rule-driven | Yes |
| Notices output | None. Table, Markdown, Json, JsonPretty with id, version, licence, URL, copyright, authors; `-d` downloads licence **files** that packages declare. No licence text field | Text/JSON list | SBOM only (CycloneDX 1.0-1.7) | None | None | Yes: PlainTextTemplate NOTICE (per-package licence texts and copyrights, Freemarker templates) | Yes, shaped to our needs |
| Offline | Global packages folder first, network only as fallback (read in source); downloads of licence files need network | unv. | Restores itself; licence resolution (`-egl`) calls GitHub API, 60 calls/hour unauthenticated | Runs on GitHub, needs API | NuGet licences read from `.nuspec` in global packages folder (default path or `NUGET_PACKAGES`) | Heavy, queries registries | Fully offline from `~/.nuget/packages` and `node_modules` |
| Native libs inside packages | No | No | No | No | No | No (ScanCode-based scan could, at large cost) | Manual supplements file |
| Effort to wire into ci.yml | Low: tool manifest + 2 steps | Low | Medium (two tools) | Low, but wrong tool | Medium | High (Docker/JVM, config repo) | Medium: write, test and own it |

## Candidate notes

### sensslen/nuget-license (NuGet package `nuget-license`) - recommended for the NuGet gate
- Apache-2.0 (GitHub licence API). v4.0.19 on 2026-11-16 moves to .NET 11 first and drops net8/net9; v4.0.17 added .NET 11. The repo multi-targets `net11.0;net10.0;net472`. The NuGet page text says "targets .NET 10.0" and lists net11.0 as compatible, so either way it runs on our SDK 11.0.100. Last commit 2026-12-02. 2.8M total downloads.
- Install: `dotnet tool install nuget-license` (the README shows `--global`; a local tool manifest `.config/dotnet-tools.json` with an exact version is the better fit for CI determinism, but the README does not mention manifests, so confirm).
- Input is `project.assets.json`, produced by the restore that `ci.yml` already runs in locked mode. It does not restore itself. Package metadata comes from the global packages folder first, then remote sources only as a fallback (source file `PackageInformationReader.cs`). So after restore it works offline.
- Options relevant to us: `-i` (project or solution), `-ji` (JSON list of inputs), `-t` (include transitive), `-a` (allow-list), `-override` (per package id + exact version; `License`, `Copyright`, `LicenseUrl` and others), `-file-mapping`, `-mapping` (URL to licence), `-ignore` (skip validation, wildcards; skipping a package does not skip its dependencies), `-exclude-projects`, `--exclude-publish-false`, `-f` (TFM), `-o JsonPretty`, `-fo` (file output), `-d` (download licence files).
- Fit for "file-only licence" packages: `Avalonia.Angle.Windows.Natives` 2.1.27548.20260419 declares `<license type="file">LICENSE</license>` and a deprecated `licenseUrl` (nuspec checked). Use `-override` with `"License": "BSD-3-Clause"` for that exact id and version, after a human has read the file. The override is keyed by exact version, so the next ANGLE bump forces a re-review. That is a feature.
- Gaps: no licence text in JSON (documented fields: PackageId, PackageVersion, LicenseInformationOrigin 0-5 where 5 = File, ValidationErrors, PackageProjectUrl, License, LicenseUrl, Copyright, Authors, Description, Summary); no deny-list by id; exit codes and handling of `MIT OR Apache-2.0` / `AND` expressions are not documented (unv., test first); the nuspec `Copyright` for native-only packages is the wrapper's, e.g. ANGLE's nuspec says "Copyright 2013-2026 The AvaloniaUI Project", not the ANGLE authors.
- Not tested here: how it treats `Avalonia.BuildServices`-style build-only packages and RID-specific native packages in `project.assets.json`.

### tomchavakis/nuget-license (`dotnet-project-licenses`)
- NuGet latest 2.7.1 (2023-03-15, 3.3M downloads, 3.0.0 alphas exist); GitHub tag v2.7.2 (2025-02-28, "quick'n'dirty net8"); last commit 2025-09-09 is a bot action bump. NuGet compatibility lists net5.0 / core3.1 / net6-7, net8+ "computed". Treat as low maintenance. Licence not stated on the NuGet page and repo licence not read (unv.). Not recommended; nuget-license above is a more active tool with the same job.

### CycloneDX for .NET (`CycloneDX` dotnet tool) + a licence evaluator
- Apache-2.0, 6.3.2 (2026-11-20), commits through 2026-11-20, net8-net10 target, 301 stars, 13M downloads. Produces a CycloneDX 1.0-1.7 SBOM. Licence resolution from GitHub (`-egl`) is rate-limited to 60/hour unauthenticated and covers only master-branch references. It has no allow-list, so we would still need an evaluator (jq or a script), which is the in-house tool anyway. Worth adopting later if an SBOM becomes a requirement (customers, procurement); not needed for NFR-15. No lock-file support documented.

### GitHub dependency-review-action - not suitable as the gate
- MIT, v5.0.1 (2026-11-17), runs on public repos (per the GitHub docs: available for all public repositories). `allow-licenses` takes SPDX ids; `deny-licenses` is deprecated; the two are mutually exclusive. Licence data comes from ClearlyDefined, non-SPDX values become `LicenseRef-clearlydefined-OTHER`.
- Deal-breakers for us: (1) "If we can't detect the license for a dependency we will inform you, but the action won't fail", which contradicts requirement 2. (2) GitHub's dependency graph table lists NuGet manifests as `.csproj`, `.nuspec`, etc. with **no NuGet lock file and no static transitive dependencies**; transitives need dependency submission. Whether Central Package Management is resolved is not documented (unv.). (3) It checks the diff of a pull request, not the full set. (4) It cannot see `Avalonia.Angle.Windows.Natives`-style file licences, and generates no notices. It could still be an extra, free PR-time vulnerability and licence hint; not a gate.

### Trivy (and Syft)
- Trivy 0.77.0 (2026-12-01), Apache-2.0. Reads `packages.lock.json` (transitive, includes dev deps), `*.deps.json`, `Directory.Packages.props`; takes licences from `.nuspec` in the global packages folder, **expression field only** (the deprecated licenseUrl is ignored), so file-only licences are UNKNOWN. Classification uses the Google categories; a custom config can move licences between categories. It does not generate notices. Good as a second, independent check, or if we want one scanner for container images later; too coarse for the gate.
- Syft 1.57.2 (2026-11-16), Apache-2.0. Lists `packages.lock.json` in its .NET cataloguer docs, but I found no evidence that it extracts NuGet licences (an issue shows empty `licenses` for another .NET cataloguer). It is an SBOM generator, not a gate. Not recommended here.

### ORT (OSS Review Toolkit)
- Apache-2.0, 100.0.0 (2026-12-03). Has analyzer, evaluator (Kotlin rules, classifications), and a `PlainTextTemplate` reporter that makes a NOTICE file with licence texts and copyrights by package. NuGet limitations per docs: no floating versions or ranges, no target framework. Needs a JVM or its Docker image, a separate configuration repository, and curation work. This is the only tool that comes close to the complete NFR-15 on its own, including a licence-text reporter, but it is far too heavy for a single-developer skeleton. Keep as a later option if commercial due diligence demands it.

### Other .NET tools found
- `dotnet-delice` (aaronpowell, MIT): groups licences by SPDX expression with an OSI/FSF conformance report; no allow-list or fail option (listed as a roadmap item). Not a gate.
- `dotnet-licenses` (ForNeVeR, MIT): designed to verify licences of files you package into your own artifacts (REUSE-style lock file); 9 stars. Not a fit.
- `NuGet.Packaging` 8.0.0 (Apache-2.0, net10/net472) contains an SPDX licence-expression parser if the in-house tool wants one; a hand-written parser for `OR`/`AND`/`WITH` is small enough that adding the dependency is not worthwhile.

### In-house C# tool ("build it ourselves")
- A .NET 10+ file-based app (`dotnet run tools/licence-gate.cs`, supported on SDK 10 and later; `#:include` for splitting into files needs SDK 10.0.300 or 11) needs no project file. Caveat from Microsoft docs: file-based apps inherit `Directory.Build.props` and `Directory.Packages.props` from parent folders, so put it in an isolated directory (e.g. `tools/licence-gate/` with its own empty `Directory.Build.props` and `Directory.Packages.props`), otherwise warnings-as-errors and CPM apply to it. It should use only the BCL (`System.Text.Json`, `System.Xml.Linq`) so the gate adds no dependencies to audit.
- Inputs: each project's `packages.lock.json` (verified locally: `resolved`, `contentHash`, `type` Direct/Transitive/Project, 25 entries for Desktop). For each package read `~/.nuget/packages/<id>/<version>/<id>.nuspec`: `<license type="expression">`, `<license type="file">` (file in the package folder), `<copyright>`, plus an overrides file. For npm read `package-lock.json` (every one of the 49 entries in the spike lockfile has a `license` field) and the `LICENSE*` file in `node_modules/<pkg>` after `npm ci`.
- Size estimate (my estimate, not measured): lock/nuspec reader about 80 lines, SPDX allow-list evaluator about 50, deny-list and overrides about 50, notices composer about 80, npm reader about 80, plus tests. Roughly 350 to 500 lines plus tests, so it is about 1.5 slices and must obey the 300-400 line slice size. It is code we own forever, including edge cases (legacy `licenseUrl`-only packages, SPDX `WITH`, packages with several nuspec variants).
- Recommended **hybrid**: use nuget-license for the NuGet licence determination and validation (the generic, fiddly part) and write only the thin notices and deny-list layer ourselves (about 200 to 300 lines including npm).

### npm candidates
| Tool | Version, date | Licence | Notes |
|---|---|---|---|
| license-checker-rseidelsohn | 5.0.1 (2026-05-27); 6.0.0-rc.1 (2026-07-15); migration guide committed 2026-12-03 | BSD-3-Clause | Has `--onlyAllow`, `--failOn`, `--production`, `--excludePrivatePackages`, `--files` (copies licence files), `--markdown`, `--clarificationsFile`. **README says it is deprecated and development moved to `@lizenz/checker`.** 5.0.1 requires node >=24 and npm >=11 with engine-strict, 12 runtime deps incl. `@npmcli/arborist`. Needs `node_modules` installed. |
| @lizenz/checker | 0.0.2 | BSD-3-Clause | Described as drop-in replacement; same engines; 0.0.x, repo `lizenz-tooling/checker`; I could not open its README (the guessed repo URL 404). Too young to pin a gate on. |
| license-checker | 25.0.1 (about 2019) | BSD-3-Clause | Abandoned. |
| @onebeyond/license-checker | 2.2.0 (2026-01-22) | MIT | "Audit your NPM dependencies and reject any forbidden license"; deny-list style. Docs not read (unv.). |
| generate-license-file | 4.2.5 (2026-08-29) | ISC | Writes a text file with the licences of production dependencies from `package.json`; config `replace`, `exclude`, `append` (good for manual supplements). No allow-list. Needs `node_modules`. Docs do not say how copyright lines are extracted. |
| In-house (see above) | n/a | n/a | Reads lockfile `license` fields; LICENSE files from `node_modules`. |

Note for npm: only the packages that esbuild actually puts in the bundle matter for the notices, but the conservative rule is "all non-dev packages in the lockfile". The esbuild and TypeScript dev dependencies are not shipped (dependencies.md rows 12 and esbuild); the gate should still check them against the allow-list (maintenance-fee style licences matter for commercial builds too), but keep them out of the notices.

## Licence check

Each tool is CI-only and not distributed, so the rule is easily met; stated anyway.

| Tool | Licence | Verdict |
|---|---|---|
| nuget-license | Apache-2.0 ([licence](https://github.com/sensslen/nuget-license/blob/main/LICENSE) via GitHub licence API) | pass |
| dotnet-project-licenses | not verified | unverified (not recommended anyway) |
| CycloneDX .NET | Apache-2.0 (README) | pass |
| dependency-review-action | MIT (README) | pass |
| Trivy, Syft, ORT | Apache-2.0 each | pass |
| license-checker-rseidelsohn, @lizenz/checker, license-checker | BSD-3-Clause (npm registry) | pass |
| generate-license-file | ISC | pass |
| @onebeyond/license-checker | MIT | pass |
| dotnet-delice, dotnet-licenses | MIT | pass |
| NuGet.Packaging | Apache-2.0 | pass |

Conditions: none for CI-only use. Output (THIRD-PARTY-NOTICES) contains third-party licence texts, which is what the notices are for. Per `docs/dependencies.md`, add whichever gate tool we adopt to the dependency table with the `license-auditor`. Supply-chain note: the tool runs with `contents: read` in CI; pin an exact version (manifest or `--version`) and consider a hash-pinned install since a hijacked tool could tamper with a gate result.

## Open risks and unknowns

1. **Not executed.** No tool was run against this repo. Unverified: nuget-license exit code on validation errors; how it evaluates `MIT OR Apache-2.0` against an allow-list; whether `project.assets.json` contains build-only (`PrivateAssets`) and all-RID native packages that we do or do not ship; whether the v4.0.19 NuGet package actually carries a net11.0 tool asset.
2. **Native libraries are not covered by any tool.** SkiaSharp and HarfBuzzSharp native assets (`HarfBuzzSharp.NativeAssets.Linux` 8.3.1.3 declares only `MIT`, copyright Microsoft), `Avalonia.Native` (macOS) and ANGLE (file licence, copyright line in the nuspec is Avalonia's) bundle third-party code (Skia, HarfBuzz, FreeType, ANGLE and others). Their texts and copyright lines must be collected by hand from the repos and package contents into `notices-supplements/`; this is also required to settle `docs/dependencies.md` rows 9 and 39. Likely supplements (to verify): Skia BSD-3-Clause, HarfBuzz "Old MIT", FreeType (FTL or GPL-2.0, choose FTL), ANGLE BSD-3-style.
3. **Licence texts.** nuget-license gives identifiers and URLs, not texts. Plan: commit a reviewed `licenses/<SPDX-id>.txt` store (verbatim from spdx.org or the project) and take per-package copyright lines from the nuspec or override; the repo LICENSE is the fallback when the nuspec copyright is empty. Whether per-package verbatim texts (for example MIT with different copyright lines) are needed or one text per SPDX id plus a package list is acceptable is a legal-style decision: counsel.
4. **Metadata can lie.** Licence fields are claims by the publisher. The `JsonSchema.Net` and `Devlooped.CredentialManager` cases show repo licence MIT while the binary carries a fee agreement. The allow-list catches these only if the nuspec says so; the id-based deny-list is the safety net.
5. **Deny-list content.** FluentAssertions 8+, JsonSchema.Net 9.x, Devlooped.CredentialManager, Avalonia.Controls.WebView 11.3.x are known from `docs/dependencies.md`. A full list of Avalonia Accelerate packages was not enumerated; check Avalonia's docs when writing the deny file.
6. **npm tooling is unsettled** (the leading tool is deprecated, its successor is 0.0.2). Defer the npm choice to slice 2b.3; the in-house reader is a safe default.
7. **File-based app caveat:** needs SDK 10+; inherits parent MSBuild/NuGet files (isolate the folder). Not an issue with SDK 11.0.100 and `global.json`.
8. **Where the gate runs:** all projects (server, tests included) should be checked with the same allow-list because the server is commercial SaaS and maintenance-fee licences apply there too; notices come only from Desktop (and the npm bundle). The Windows/macOS client job is not needed for the gate because the lock files are platform-neutral (the Desktop lock already contains all platform natives).
9. **Weak copyleft handling policy:** LGPL/MPL are excluded from the allow-list, so they fail until a reviewed per-package override with a justification is added. Overrides in nuget-license replace the licence string, so a reviewed override for an LGPL package must also name an allowed id; use `-ignore` (skips validation) only with a comment and a dependencies.md row.

## Proposed wiring (for the slice brief, not final)

- `.config/dotnet-tools.json` pins `nuget-license` to an exact version.
- New step in `build-test` after "Restore (locked)": `dotnet tool restore`, then `dotnet nuget-license -i TodoApp.slnx -t -a licenses/allowed.json -override licenses/overrides.json -ignore ... -o JsonPretty -fo artifacts/licences.json` (use `-ji` with a project list if `.slnx` is not accepted; the README mentions `.sln` only, so verify).
- Second step: `dotnet run tools/licence-gate/Gate.cs -- --deny licenses/deny.json --licences artifacts/licences.json --shipped src/Client/TodoApp.Desktop --notices THIRD-PARTY-NOTICES.txt`.
- Upload `THIRD-PARTY-NOTICES.txt` as a workflow artifact; open question below whether it is also committed and diff-checked.
- Deterministic output: sorted by package id then version, LF line endings, no timestamps.

## Open questions for the user

1. Commit `THIRD-PARTY-NOTICES` and fail CI when it is stale, or generate it only as a release artifact? (Committing gives reviewable diffs; artifact-only avoids noise.)
2. Is the hybrid acceptable (external nuget-license plus about 200 to 300 lines of in-house C#), or do you prefer zero external tool dependencies (fully in-house, about 400 to 500 lines and more to maintain)?
3. Should the gate run on all projects, including server and tests, with one allow-list? (Recommended: yes.)
4. Weak copyleft and file-only licences: accept the process "reviewed override per exact version, with a row in `docs/dependencies.md`"?
5. Allow-list contents beyond MIT, Apache-2.0, BSD-2/3, ISC: 0BSD, Zlib, CC0-1.0, Unlicense, BlueOak-1.0.0 and PostgreSQL (server only)? Decide per list entry.
6. Should an SBOM (CycloneDX) be a goal now? If yes, add CycloneDX .NET as a separate CI artifact; it is independent of the gate.
7. Is a Windows-targeted or RID-specific publish going to be the shipped form? If so the notices should be generated from that publish's `project.assets.json`, not the portable lock file.

## Sources

- nuget-license: [repo and README](https://github.com/sensslen/nuget-license), [raw README](https://raw.githubusercontent.com/sensslen/nuget-license/main/README.md), [releases API](https://api.github.com/repos/sensslen/nuget-license/releases?per_page=3), [commits](https://api.github.com/repos/sensslen/nuget-license/commits?per_page=3), [licence API](https://api.github.com/repos/sensslen/nuget-license/license), [NuGet page](https://www.nuget.org/packages/nuget-license), [override doc](https://raw.githubusercontent.com/sensslen/nuget-license/main/docs/override-package-json.md), [output JSON doc](https://raw.githubusercontent.com/sensslen/nuget-license/main/docs/output-json.md), [ignored packages doc](https://raw.githubusercontent.com/sensslen/nuget-license/main/docs/ignored-packages-json.md), [file mappings doc](https://raw.githubusercontent.com/sensslen/nuget-license/main/docs/licensefile-mappings-json.md), [allowed licences doc](https://raw.githubusercontent.com/sensslen/nuget-license/main/docs/allowed-licenses-json.md), [csproj](https://raw.githubusercontent.com/sensslen/nuget-license/main/src/NuGetUtility/NuGetUtility.csproj), [PackageInformationReader.cs](https://raw.githubusercontent.com/sensslen/nuget-license/main/src/NuGetUtility/PackageInformationReader/PackageInformationReader.cs)
- tomchavakis: [releases API](https://api.github.com/repos/tomchavakis/nuget-license/releases?per_page=3), [commits](https://api.github.com/repos/tomchavakis/nuget-license/commits?per_page=2), [NuGet dotnet-project-licenses](https://www.nuget.org/packages/dotnet-project-licenses)
- CycloneDX: [repo](https://github.com/CycloneDX/cyclonedx-dotnet), [releases API](https://api.github.com/repos/CycloneDX/cyclonedx-dotnet/releases?per_page=3), [commits](https://api.github.com/repos/CycloneDX/cyclonedx-dotnet/commits?per_page=1), [NuGet](https://www.nuget.org/packages/CycloneDX)
- GitHub: [dependency-review-action](https://github.com/actions/dependency-review-action), [releases API](https://api.github.com/repos/actions/dependency-review-action/releases?per_page=3), [about dependency review](https://docs.github.com/en/code-security/supply-chain-security/understanding-your-software-supply-chain/about-dependency-review), [dependency graph ecosystems](https://docs.github.com/en/code-security/supply-chain-security/understanding-your-software-supply-chain/dependency-graph-supported-package-ecosystems)
- Trivy: [.NET coverage](https://trivy.dev/latest/docs/coverage/language/dotnet/), [licence scanner](https://trivy.dev/latest/docs/scanner/license/), [releases API](https://api.github.com/repos/aquasecurity/trivy/releases?per_page=2), [licence API](https://api.github.com/repos/aquasecurity/trivy/license)
- Syft: [README](https://raw.githubusercontent.com/anchore/syft/main/README.md), [releases API](https://api.github.com/repos/anchore/syft/releases?per_page=2), [dotnet capability docs (via search)](https://oss.anchore.com/docs/capabilities/dotnet/), [issue 2697](https://www.github.com/anchore/syft/issues/2697)
- ORT: [analyzer docs](https://oss-review-toolkit.org/ort/docs/tools/analyzer), [reporter docs](https://oss-review-toolkit.org/ort/docs/tools/reporter), [releases API](https://api.github.com/repos/oss-review-toolkit/ort/releases?per_page=3), [licence API](https://api.github.com/repos/oss-review-toolkit/ort/license)
- Other .NET tools: [dotnet-delice](https://github.com/aaronpowell/dotnet-delice), [dotnet-licenses](https://www.github.com/ForNeVeR/dotnet-licenses), [NuGet.Packaging](https://www.nuget.org/packages/NuGet.Packaging), [NuGet.Client licence](https://github.com/NuGet/NuGet.Client/blob/dev/LICENSE.txt)
- npm: [license-checker-rseidelsohn registry 5.0.1](https://registry.npmjs.org/license-checker-rseidelsohn/5.0.1), [repo](https://github.com/RSeidelsohn/license-checker-rseidelsohn), [releases API](https://api.github.com/repos/RSeidelsohn/license-checker-rseidelsohn/releases?per_page=3), [@lizenz/checker registry](https://registry.npmjs.org/@lizenz%2fchecker/latest), [license-checker registry](https://registry.npmjs.org/license-checker/latest), [@onebeyond/license-checker registry](https://registry.npmjs.org/@onebeyond/license-checker/latest), [onebeyond releases API](https://api.github.com/repos/onebeyond/license-checker/releases?per_page=2), [generate-license-file registry](https://registry.npmjs.org/generate-license-file/latest), [generate-license-file repo](https://github.com/TobyAndToby/generate-license-file), [releases API](https://api.github.com/repos/TobyAndToby/generate-license-file/releases?per_page=3)
- Package metadata checked: [Avalonia.Angle.Windows.Natives nuspec](https://api.nuget.org/v3-flatcontainer/avalonia.angle.windows.natives/2.1.27548.20260419/avalonia.angle.windows.natives.nuspec), [HarfBuzzSharp.NativeAssets.Linux 8.3.1.3 nuspec](https://api.nuget.org/v3-flatcontainer/harfbuzzsharp.nativeassets.linux/8.3.1.3/harfbuzzsharp.nativeassets.linux.nuspec)
- .NET: [File-based apps (Microsoft Learn)](https://learn.microsoft.com/en-us/dotnet/core/sdk/file-based-apps)
- Local: `/Users/johnlindstrom/todonotes/notes/docs/dependencies.md`, `/Users/johnlindstrom/todonotes/notes/.github/workflows/ci.yml`, `/Users/johnlindstrom/todonotes/notes/Directory.Packages.props`, `/Users/johnlindstrom/todonotes/notes/src/Client/TodoApp.Desktop/packages.lock.json`, `/Users/johnlindstrom/todonotes/notes/spikes/editor/EditorSpike/web/package-lock.json`
