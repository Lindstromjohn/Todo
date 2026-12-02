# 0016. Modular monolith: Contracts + implementation per module, with a host-owned unit of work for note saves

- Status: Accepted
- Date: 2026-12-02
- Requirements: NFR-12, FR-33
- Related: ADR-0008, ADR-0009, docs/architecture-options.md D10

## Context
Modules must own their data and stay extractable (CLAUDE.md). Saving a note together with its new todos touches Notes and Todos, and the user should see it as all-or-nothing.

## Options considered
- **Modules + a shared host transaction** (chosen).
- **Modules with no shared transaction:** two idempotent calls, plus a "pending source" reconciliation state.
- **One project with folders:** boundaries by convention only.

## Decision
- **Repository:** one repo.
- **Server modules:** `Identity`, `Workspaces`, `Todos` (owns `TodoSource` and `AnchorOccurrence`), `Notes` and `Changes` now. Each is a `Contracts` project plus an implementation project, with its own Postgres schema and migrations. Architecture tests enforce the boundaries.
- **Shared transaction:** per request, the host owns one `NpgsqlConnection` and transaction (the unit of work), and module `DbContext`s join it inside their own infrastructure code. Module contracts never expose EF or connection types. Each module appends its change rows through the `Changes` contract in the same unit of work.
- **Client projects:** `Client.Core`, `Notes.Syntax`, `Editor.Abstractions` plus the chosen editor, and `Desktop`.

## Consequences
- Positive: atomic note+todo saves. Compiler-enforced boundaries.
- Negative / accepted trade-offs: the unit of work is the one documented exception to "modules share nothing". If a module is extracted, this flow becomes a saga.
- Follow-ups: an architecture-test library (ArchUnitNET, Apache-2.0, or NetArchTest, MIT).
- Revisit if: a module is extracted into a service.
