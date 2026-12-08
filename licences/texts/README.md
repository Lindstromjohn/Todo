# Licence texts

One file per licence identifier, used by `TodoApp.Tools.Licences notices` to build THIRD-PARTY-NOTICES (ADR-0025).
The file name (without `.txt`) is the identifier used in licence reports and `licences/bundled-components.json`.

| Files | Source |
|---|---|
| MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, Zlib, IJG, FTL, libpng-2.0 | SPDX license-list-data (CC0-1.0), `text/<id>.txt` at commit `cc4fe1ac462bd3ad3c81a07234baf7d9541ee871`, retrieved 2026-12-08. Verbatim. |
| LicenseRef-Adobe-DNG-SDK | The "DNG SDK" section of `THIRD-PARTY-NOTICES.txt` in SkiaSharp.NativeAssets.Linux 3.119.4. Verbatim. See OQ-22. |
| LicenseRef-HarfBuzz-Old-MIT | The HarfBuzz section of `THIRD-PARTY-NOTICES.txt` in HarfBuzzSharp.NativeAssets.Linux 8.3.1.3, with its (outdated) copyright lines removed; the current lines are in `licences/bundled-components.json`. |

Add a text only together with an audit row in `docs/dependencies.md`.
