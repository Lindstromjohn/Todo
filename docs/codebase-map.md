# Codebase map (updated 2026-12-04)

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

## Projects

| Project | Kind | Entry point | Purpose | Since |
|---|---|---|---|---|
| `src/Server/TodoApp.Server.Host` | ASP.NET Core web app | `Program.cs` | Server composition root. Now: one placeholder endpoint `GET /` | 2a.1 |
| `src/Client/TodoApp.Desktop` | Avalonia 12 desktop app | `Program.cs` → `App.axaml.cs` → `MainWindow` | Desktop client. Now: an empty window | 2a.1 |

Each project folder holds a `packages.lock.json` (committed) with the exact resolved package versions.

## Tests

None yet; the first test project arrives in 2a.2/2a.3.

## Not production code

- `spikes/`: throwaway experiments (editor spike). Excluded from the code standards and the solution.
