# 0025. Licence gate with nuget-license; third-party notices from a small in-house tool

- Status: Accepted
- Date: 2026-12-08
- Requirements: NFR-15
- Related: ADR-0018, ADR-0023, docs/research/licence-gate.md, docs/dependencies.md

## Context
NFR-15 and ADR-0018 require CI to fail on non-permissive or paid licences and to generate a third-party notices file. The licensing rule in CLAUDE.md applies to the whole product: the client is distributed closed source, and no AGPL code may run in the server. Our audits found licences that a tool can't read cleanly. ANGLE's licence is a file with no standard licence identifier, and the native libraries inside the SkiaSharp and HarfBuzz packages carry the wrapper's copyright, not the native authors'. The research compared seven tools. A scratchpad trial of `nuget-license` 4.0.19 on our repo on 2026-12-08 showed the following:
- it has a net11.0 build and reads `TodoApp.slnx`
- its exit code is the number of violations
- the current 65 packages pass the allow-list
- it can't produce usable licence texts: its downloads are mostly HTML pages

## Options considered
### Option A: hybrid, `nuget-license` plus a small in-house notices tool (chosen)
- Pro: a maintained tool does the gate (Apache-2.0, released 2026-11), and our own code stays small (~200–300 lines).
- Con: one external CI tool to keep up to date.
### Option B: fully in-house
- Pro: no external tool, full control.
- Con: ~350–500 lines plus tests to maintain.
### Option C: the gate now, notices in phase 3
- Pro: the smallest slice.
- Con: leaves NFR-15 half done until packaging.
### Rejected tools
- **GitHub dependency-review-action:** doesn't fail on unknown licences and can't read NuGet lock files.
- **Trivy:** reports file-only licences as UNKNOWN and has no notices output.
- **ORT:** needs a JVM or Docker and a curation setup.
- **tomchavakis `dotnet-project-licenses`:** no release since 2023.

## Decision
**Gate with `nuget-license` in CI over all projects. A small in-house C# tool composes `THIRD-PARTY-NOTICES` for the shipped client.** The tool is proven on our repo, and our own code is limited to the part no tool does well.

- **Scope:** server, client and tests share one allow-list. Notices are generated for `TodoApp.Desktop` only.
- **Allow-list (minimal):** MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC. Any other licence fails until it is added deliberately, with an audit row in `docs/dependencies.md`.
- **Overrides:** keyed by exact package id and version, reviewed, with an audit row. This covers file-only licences such as ANGLE. Weak copyleft never passes silently.
- **Deny-list:** a short list of packages known to need a paid licence despite permissive-looking metadata. The in-house tool checks it.
- **Notices:** built from committed standard licence texts and hand-written supplements for the bundled native libraries (Skia, HarfBuzz, ANGLE, macOS natives). The file is a **CI artifact** on every run; it gets committed and bundled when packaging starts (phase 3).
- **npm:** decided in 2b.3. The leading tool is deprecated and its successor is immature, so the default is extending the in-house tool.

## Consequences
- Positive:
  - every PR re-checks the whole resolved dependency tree, including transitive packages
  - a licence change on a version bump fails CI before it reaches a release
  - an exact-version override forces a fresh review whenever that package is bumped
- Negative / accepted trade-offs:
  - the notices file isn't reviewed in PR diffs, only in the CI artifact
  - the native-library supplements are maintained by hand
  - CI depends on one more external tool
- Follow-ups:
  - 2a.2.2a: the gate in CI
  - 2a.2.2b: the notices tool with tests
  - 2b.3: npm coverage
  - phase 3: commit and bundle the notices; decide whether notices come from the RID-specific publish assets; consider a CycloneDX SBOM
- Revisit if: `nuget-license` becomes unmaintained or misreads licences; distribution starts (phase 3); a non-permissive licence becomes necessary.
