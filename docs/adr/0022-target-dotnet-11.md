# ADR-0022: Target .NET 11

## Status
Accepted (2026-12-04). Supersedes the version numbers in ADR-0008 (EF Core 10 / Npgsql 10.x → 11) and the "current .NET LTS" rule in CLAUDE.md.

## Context
Implementation starts now (task 2a.1). The plan assumed .NET 10 because it is the LTS release. Since Microsoft extended STS support to 24 months, **.NET 10 (LTS) and .NET 11 (STS) both reach end of support on 14 Nov 2028** (Microsoft release index, `builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json`, checked 2026-12-04). Either way, the product moves to .NET 12 or later before that date.

Ecosystem check on NuGet (2026-12-04):
| Package | .NET 11 status |
|---|---|
| EF Core 11.0.0 | stable since 2026-11-10 |
| Npgsql.EntityFrameworkCore.PostgreSQL 11.0.0 | stable since 2026-11-20 |
| OpenIddict 7.10.1 (server, client, SystemIntegration) | explicit `net11.0` builds |
| Avalonia 12.2.1, Avalonia.Controls.WebView 12.1.2 | `net8.0`/`net10.0` builds, consumed by a `net11.0` app |
| xUnit v3, Testcontainers, ArchUnitNET, CommunityToolkit.Mvvm | older targets, run on .NET 11 |

The editor spike was rebuilt for `net11.0` and run on macOS: self-test 7/7, cold start 680 ms, keystroke p95 3 ms, frame p95 18 ms, bridge p95 1 ms; AvaloniaEdit also passes. The first CodeMirror self-test and typing run timed out once and passed on every rerun; not reproduced (see docs/research/editor-spike.md).

## Options considered
- **.NET 10 (LTS):** 15 patches, stack proven in the spike. Same end of support as .NET 11.
- **.NET 11 (STS):** newer C# and runtime; libraries ready; brand new (11.0.0, no patches yet), but it matures during the months of building before release.

## Decision
Target **.NET 11** (`net11.0`) for server, client and tests. SDK pinned in `global.json` to **11.0.100** with `rollForward: latestFeature`. Data access: **EF Core 11 + Npgsql 11.x** (the rest of ADR-0008 is unchanged).

## Consequences
- ADR-0008's title and version numbers are superseded; its other content stands.
- A planned upgrade to .NET 12 (LTS, expected Nov 2027) or later must happen before 14 Nov 2028 (risk R18 in the plan).
- Avalonia runs through its `net10.0` build until it ships `net11.0` builds; client issues on .NET 11 are a watch item (R18).
- .NET MAUI 11 targets .NET 11, so the open mobile choice is no longer constrained by a .NET 10 baseline.
