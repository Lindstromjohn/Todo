# 0026. Native components are reviewed entries, not allow-list licences; notices print each licence text once

- Status: Accepted
- Date: 2026-12-08
- Requirements: NFR-15
- Related: ADR-0025, OQ-22, docs/dependencies.md ("Bundled native components"), licences/texts/README.md

## Context
The native-library audit of 2026-12-08 found third-party code compiled into packages that declare plain "MIT":
- FreeType (FTL, Linux only)
- libjpeg-turbo (IJG + BSD-3-Clause + Zlib)
- zlib (Zlib)
- libpng (libpng-2.0)
- HarfBuzz ("Old MIT", no SPDX id)
- the Adobe DNG SDK (a custom licence whose indemnity clause awaits legal advice, OQ-22)

None of these licences is on the ADR-0025 allow-list, and the `nuget-license` gate can't see them, because it reads only package metadata. The notices still have to credit them, and some of them require specific acknowledgement lines. OQ-25 asked how to govern them.

## Options considered
### Governance
- **Reviewed entries (chosen).** Each component is an entry in `licences/bundled-components.json`, backed by an audit row and keyed by exact package versions. The allow-list keeps covering NuGet metadata only.
- **Extend the allow-list** to FTL, IJG, Zlib, libpng-2.0 and the two custom licences. One policy file, but NuGet packages with those licences would then pass the gate without review, and Adobe's licence would be allow-listed before legal has answered.
### Licence texts in the notices
- **Once per licence (chosen).** A "Licence texts" section at the end. About 10 texts, and the file stays readable.
- **Full text per component.** About 40 repeated copies.
### Source of the texts
- **SPDX license-list-data (chosen).** CC0, pinned to a commit. Custom licences are copied from the package files.
- **Extract from each package.** Most packages ship only an SPDX id, so a fallback would be needed anyway.

## Decision
**Bundled native components are reviewed entries in `licences/bundled-components.json`, and the allow-list stays for package metadata.** The notices print each licence text once, using SPDX texts plus the two custom texts. Each entry records a human decision about a binary that no tool can inspect, which is the same idea as the overrides in ADR-0025.

## Consequences
- Positive:
  - a package bump (for example SkiaSharp) fails CI until its native contents are re-audited
  - credits that a licence requires appear in an "Acknowledgements" section
  - CI doesn't fail on the Adobe DNG SDK, a known issue already tracked in OQ-22
- Negative / accepted trade-offs:
  - the component list is maintained by hand, from audits
  - a component that the audit missed is also missing from the notices
- Follow-ups:
  - before distribution (phase 3), confirm which code is linked into the ANGLE library; the Vulkan shader tooling (glslang and related code) is excluded until confirmed
  - re-check the libjpeg-turbo and FreeType copyright years against the shipped sources
  - OQ-22 (legal review of the Adobe DNG SDK licence)
- Revisit if: a NuGet package itself declares one of these licences, or the number of components grows enough that hand-curating them becomes error-prone.
