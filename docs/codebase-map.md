# Codebase map (updated 2026-12-08)

Where things live in the code. The planned full layout is in `architecture.md` §9; this file lists only what exists.

## Root build files

| File | Purpose |
|---|---|
| `TodoApp.slnx` | The solution: the list of projects that `dotnet build`/`dotnet test` and the IDE work on together |
| `global.json` | Pins the .NET SDK (11.0.100, `latestFeature`) |
| `Directory.Build.props` | Settings every project inherits: net11.0, nullable, warnings as errors, analyzers |
| `Directory.Packages.props` | The one place NuGet package versions are set (central package management, lock files, audit) |
| `.editorconfig` | Code style and analyzer severities; standards are build errors |
| `.gitattributes` / `.gitignore` | LF line endings; ignored build output |
| `.github/workflows/ci.yml` | CI on PRs into `main` and pushes to `main` (ADR-0023): Linux restore, licence gate, build, licence report + deny-list check, notices (uploaded as the `licences` artifact), format check, test; desktop build on macOS and Windows |
| `LICENSE` | All rights reserved (ADR-0024) |
| `dotnet-tools.json` | .NET local tools pinned for this repo (`dotnet tool restore`): `nuget-license` 4.0.19 |
| `licences/allowed-licences.json` | Licence gate allow-list (ADR-0025): MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, PostgreSQL |
| `licences/denied-packages.json` | Deny-list: packages needing a paid licence despite permissive metadata, as NuGet version ranges with reasons (ADR-0025) |
| `licences/bundled-components.json` | Third-party code compiled into native libraries, per exact package version, with licences, copyright and required credits (ADR-0026) |
| `licences/texts/` | One licence text per identifier (`MIT.txt`, `FTL.txt`, …); sources in its README |
| `licences/overrides.json` | Reviewed licence facts per exact package version (each has a row in `docs/dependencies.md`) |

## Projects

| Project | Kind | Entry point | Purpose | Since |
|---|---|---|---|---|
| `src/Server/TodoApp.Server.Host` | ASP.NET Core web app | `Program.cs` (registration, then the pipeline in order) | Server composition root. `Observability/`: JSON logs, correlation header, request log allow-list (ADR-0027). `Health/`: `/health/live`, `/health/ready`. `Database/`: the Npgsql data source (connection pool, `ConnectionStrings:TodoApp`, required at startup) and the readiness check. `Transactions/`: `UnitOfWork` + `UnitOfWorkFilter`, attached to write endpoints with `.WithUnitOfWork()` (ADR-0016). OpenAPI at `/openapi/v1.json` in Development | 2a.1, 2a.3a–b |
| `tools/TodoApp.Tools.Licences` | Console app (CI only) | `Program.cs` | `Program.cs` picks a command in `Commands/`: `check-denied` (deny-list, `DenyList/`) and `notices` (THIRD-PARTY-NOTICES, `Notices/`: `NoticesCheck` finds gaps, `NoticesComposer` writes the text). Shared report reading in `Reports/` | 2a.2.2b |
| `src/Client/TodoApp.Desktop` | Avalonia 12 desktop app | `Program.cs` → `App.axaml.cs` → `MainWindow` | Desktop client. Now: an empty window | 2a.1 |

Each project folder holds a `packages.lock.json` (committed) with the exact resolved package versions.

## Tests

| Project | Covers | Since |
|---|---|---|
| `tests/TodoApp.Tools.Licences.Tests` | Deny-list matching, notices completeness and layout, all three file readers | 2a.2.2b–c |
| `tests/TodoApp.Server.Host.Tests` | The host in memory via `HostFactory` (real config + `Logging/CapturingLoggerProvider`): health (incl. database down), correlation ID and request line, content-free logs (NFR-07), OpenAPI by environment, startup without a connection string; `Transactions/`: commit/rollback rules against a real PostgreSQL. `Database/PostgresFixture`: one Testcontainers PostgreSQL per test run (image pinned by digest) | 2a.2.1, 2a.3a–b |

Run all tests with `dotnet test` (xUnit v3 on Microsoft.Testing.Platform, set in `global.json`).

## Not production code

- `spikes/`: throwaway experiments (editor spike). Excluded from the code standards and the solution.
