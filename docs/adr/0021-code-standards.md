# ADR-0021: Code standards and code structure conventions

## Status
Accepted (2026-12-03)

## Context
Implementation starts slice by slice (docs/way-of-working.md). The user reviews every slice and must be able to reason about the code (way-of-working goal). Conventions decided up front keep review focused on design and avoid retrofitting. ADR-0016 fixes the module boundaries; this ADR fixes the conventions *inside* them. Full standards: `docs/code-standards.md`.

## Options considered
| Topic | Options | Chosen |
|---|---|---|
| Layout inside a server module | feature folders / layers (clean architecture) / flat | **Feature folders** (+ `Domain/`, `Persistence/`) |
| Expected failures (not found, 409, validation) | in-house Result values / exceptions + middleware / Result library (ErrorOr, FluentResults, OneOf) | **In-house `Result<T>`**, mapped once to ProblemDetails; exceptions only for bugs |
| API style | minimal APIs / controllers | **Minimal APIs**, one endpoint file per feature |
| Data access | `DbContext` directly / repository per aggregate | **`DbContext` directly**, one per module |
| Desktop MVVM | CommunityToolkit.Mvvm / ReactiveUI / plain INotifyPropertyChanged | **CommunityToolkit.Mvvm** |
| Tests | xUnit v3 + Assert / xUnit v3 + Shouldly / NUnit / MSTest | **xUnit v3 + built-in Assert** |
| Test doubles | hand-written fakes / NSubstitute by default / Moq | **Hand-written fakes**; NSubstitute when clearly cheaper; no Moq |
| Commit messages | Conventional Commits / free-form imperative / slice-id prefix | **Free-form imperative** |

## Decision
Adopt `docs/code-standards.md` as agreed on 2026-12-03, with the choices above. Style rules are enforced by tooling (`.editorconfig`, analyzers, `dotnet format`, ESLint/Prettier, ArchUnitNET) set up in task 2a.1.

## Consequences
- A feature is one folder: endpoint, request/response, handler. Reviews of a slice usually touch one folder per module.
- Failure paths are visible in handler signatures; one mapping to RFC 9457 ProblemDetails per server.
- No repository layer: module tests that touch persistence are integration tests against real PostgreSQL (Testcontainers).
- New packages: CommunityToolkit.Mvvm (distributed), xUnit v3, Testcontainers, Microsoft.Extensions.TimeProvider.Testing, optionally NSubstitute (test-only). All go through the license-auditor (`docs/dependencies.md`).
- The standards document is revisable; changes are recorded in its changelog, and a change to a choice in the table above supersedes this ADR.
