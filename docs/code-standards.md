# Code standards

Status: **Agreed 2026-12-03** (ADR-0021). Not set in stone: revise together, record changes in the changelog. Licences of the named packages: `docs/dependencies.md`.
Scope: production code in `src/` and `tests/`. Spikes are exempt. Enforced by tooling where possible (`.editorconfig`, analyzers, `dotnet format`, ESLint, ArchUnitNET), so that review time goes to design, not style.

## 1. Principles
- **Simple first.** Each abstraction names the requirement it serves (CLAUDE.md). No interface with a single implementation unless it's a module boundary, a test seam for I/O, or the editor abstraction.
- **Readable over concise.** Code is read in review; optimise for the reader who didn't write it. Prefer clear names, explicit steps and intermediate variables with meaningful names over dense one-liners, clever LINQ chains or nested ternaries. Shorter is only better when it is also clearer.
- **Highly structured.** Every piece of code has an obvious home given the conventions below (module, feature folder, type). Consistent shapes across features: the same file roles, the same handler/endpoint pattern, the same order of members. A reader who knows one feature can navigate any other.
- **Reuse deliberately.** Extract shared code when the duplicated pieces represent the *same* concept and would change together; keep duplication when the similarity is incidental or the shared version would need flags, generics or extra layers to fit every caller. Weigh duplication against added complexity case by case, and **consult the user when the trade-off isn't clear**; note such decisions in the slice's guided tour.
- **Small, focused types and functions.** One reason to change. A file over ~300 lines or a method over ~40 lines is a smell to discuss, not a hard limit.
- **Make illegal states unrepresentable** where it's cheap: value objects for ids and anchors, enums over strings, required members.

## 2. Solution and module structure
- **Root name: `TodoApp`** for all projects and namespaces (the product is called "todo" for now; `TodoApp` avoids clashing with the domain class `Todo`). Renaming later is a mechanical change.
- Per server module: `TodoApp.<Module>.Contracts` (public API: interfaces, DTOs, events), `TodoApp.<Module>` (implementation, everything `internal`), `TodoApp.<Module>.Tests`. ArchUnitNET enforces that modules only reference each other's Contracts (ADR-0016).
- **Inside a module: feature folders** (`Todos/Create/…`, `Todos/Complete/…`, plus `Domain/` for entities and value objects) rather than layers (`Domain/Application/Infrastructure`).
- Folder = namespace. File-scoped namespaces. One top-level type per file, file named after it.
- `internal` by default; `public` only in Contracts and in the host. `sealed` by default; unseal deliberately.

## 3. Types and members
- **Records** for DTOs, messages and value objects; **classes** for entities and services.
- **Static / non-member functions** for pure logic with no state or dependencies: parsing (`Notes.Syntax`), validation rules, mapping. Easy to test, no mocks.
- **Instance members** when the logic uses the object's state or injected dependencies.
- **Extension methods** only for genuine "reads like a member" helpers on types we don't own (e.g. DI registration `AddTodosModule()`); not as a way to scatter domain logic.
- Entities protect their invariants: state changes go through methods (`todo.Complete(clock)`), not public setters.
- Constructor injection only; primary constructors are fine for services. No service locator, no static mutable state.
- Time and ids via injected `TimeProvider` and an id generator, so tests are deterministic.

## 4. Errors
- **Expected outcomes are return values, bugs are exceptions.** Not found, conflict (409, stale revision, anchor collision), validation → a small `Result<T>`/error union type (in-house, no library) returned from handlers and mapped once to RFC 9457 ProblemDetails at the endpoint. Unexpected failures throw and are handled by one global handler.
- Never swallow exceptions; never catch `Exception` except at boundaries (global handler, bridge message loop) where it's logged and translated.
- Guard clauses at public boundaries (`ArgumentNullException.ThrowIfNull`, validation on DTOs).

## 5. Async and resources
- Async all the way; no `.Result` / `.Wait()`. `CancellationToken` is the last parameter of every async method that does I/O, and is passed on.
- `Async` suffix on async methods. `ConfigureAwait` not needed in app code.
- `await using` / `using` for disposables; no finalizers.

## 6. Naming and formatting (enforced by `.editorconfig` + `dotnet format` in CI)
- Rules are in `.editorconfig`. Rules the standards state are build errors; matters of taste are editor suggestions. A few rules (IDE0049, IDE0003) only run in the IDE and in `dotnet format`, so Claude runs `dotnet format --verify-no-changes` before handing over a slice, and CI runs it on every pull request and on `main` (ADR-0023).
- Microsoft .NET naming: `PascalCase` types/members, `camelCase` locals/parameters, `_camelCase` private fields, `I` prefix for interfaces, no Hungarian notation.
- `var` when the type is obvious from the right-hand side; explicit type otherwise.
- Braces always; one statement per line; expression-bodied members for one-liners.
- Nullable enabled, warnings as errors, .NET analyzers at the `Recommended` level; suppressions need a justification comment.

## 7. Server specifics
- **API: ASP.NET Core minimal APIs**, one endpoint group per module, registered by the module's `Map<Module>Endpoints()`. One endpoint file per feature folder; endpoints are thin and call the feature's handler.
- **Persistence: use EF Core's `DbContext` directly** inside the module (it already is a unit of work and repository); no generic repository layer. One `DbContext` and schema per module; migrations per module.
- Queries return DTOs (projection), not tracked entities, across the module boundary.
- **Logging:** structured message templates via the `LoggerMessage` source generator; **never log content payloads** (NFR-07, ADR-0018), enforced by the content-free logging test.
- Authorization checked in the module's application code for every read and write (DoD 4b: cross-user denial tests).

## 8. Desktop client specifics
- **MVVM with CommunityToolkit.Mvvm** (source-generated observable properties and commands). Views have no logic beyond binding; view models are testable without Avalonia.
- `Client.Core` holds API client, sync, local drafts and view models' non-UI logic; it doesn't reference Avalonia.
- The editor is reached only through `IEditorSurface` (ADR-0019); bridge messages are versioned, validated records on both sides.

## 9. TypeScript (editor package)
- `strict: true`, no `any` (use `unknown` + narrowing), ESLint + Prettier in CI.
- Pure functions for anchor recognition and parsing, shared test vectors with C# (`tests/fixtures/anchor-grammar.json`).
- Bridge message types defined once and mirrored in C#; a test checks they match.

## 10. Tests
- **Framework: xUnit v3 with the built-in `Assert`**, run by Microsoft.Testing.Platform (`global.json`). Test projects live in `tests/TodoApp.<Project>.Tests/`; CA1707 is off there so test names can use underscores. No assertion library for now (Shouldly may be proposed later if messages feel weak). **No FluentAssertions** (licence, see `docs/dependencies.md`).
- **Test doubles: hand-written fakes** (plus Microsoft's `FakeTimeProvider`); NSubstitute only when a fake would clearly be more work. No Moq.
- Integration tests against real PostgreSQL via Testcontainers; no in-memory EF provider.
- Test names state behaviour: `Complete_WhenAlreadyCompleted_IsIdempotent`.
- Every bug fix starts with a failing test.
- **Red/green TDD for logic-heavy code:** parsers (`Notes.Syntax`, anchor grammar), domain rules (revisions, promotion, `source_removed`), merge and sync logic. Write the failing test first, see it fail for the right reason, then make it pass with the simplest change, then refactor. For glue code (DI wiring, endpoint mapping, view bindings), tests written alongside are enough.
- **Root cause before fix:** when something fails, find out *why* before changing code. Reproduce it, read the actual error and stack trace, form one hypothesis and test it; no "try changes until it passes". If the cause isn't understood, stop and say so (docs/way-of-working.md stop rules). The guided tour names the root cause of any bug fixed in a slice.

## 11. Comments and documentation
- Comments explain **why**, not what. Link the requirement or ADR when the reason lives there (`// ADR-0020: one save in flight`).
- XML doc comments on public Contracts members; not required on internal code.
- No commented-out code; no TODO without an issue or OQ reference.

## 12. Dependencies
- Every new package goes through the license-auditor and is recorded in `docs/dependencies.md` before it's merged.
- Central package management (`Directory.Packages.props`); exact versions; Dependabot or manual monthly updates (decide in M3a).

## 13. Git
- **Commit messages: free-form imperative.** A summary line in the imperative mood (`Add complete/uncomplete endpoints for todos`), ≤ 72 characters, no type prefix; a body that explains why and references the slice, requirements or ADRs.
- One slice = one commit (or a few logical ones), on a `slice/<task>-<name>` branch (docs/way-of-working.md).

## Changelog
- 2026-12-04: added red/green TDD for logic-heavy code and root cause before fix (ideas borrowed from the Superpowers plugin).
- 2026-12-03: added principles: highly structured code, deliberate reuse (consult the user when unsure), readable over concise.
- 2026-12-03: agreed. Choices: feature folders, in-house Result values, minimal APIs, DbContext directly, CommunityToolkit.Mvvm, xUnit v3 + Assert, hand-written fakes, free-form imperative commit messages.
- 2026-12-03: first draft.
