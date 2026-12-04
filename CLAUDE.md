# CLAUDE.md

## Project

This is a todo-centric app for organizing life and work. The todo is the central concept; notes, workspaces and tags exist to create todos, give them context, and help find them. A key feature: inline commands in notes (e.g. `%todo …`) create todos that stay linked to the line they came from.

It is built in C#: a server as a modular monolith, a cross-platform desktop client first, mobile later. It is single-user at first, but designed for multiple users, sharing and commercial use.

## Current phase: WALKING SKELETON (phase 2)

The plan is approved (`docs/implementation-plan.md`, milestones M2a and M2b). Application code is written **only slice by slice, following the way of working below**: a brief with a design sketch that I approve first, then uncommitted changes for local review. Spikes still go in `spikes/` and are never production code.

Phases: 1) plan → 2) walking skeleton → 3) CI/CD and operations → 4) feature milestones. Update this section when the phase changes.

## Key documents

Read the relevant documents before answering design questions. Keep them current, because they hold the project's state, not the chat.

- `docs/brief.md`: the original brief, covering requirements, decisions so far, known tensions, open questions and the process to follow. **Start here.**
- `docs/requirements.md`: cleaned-up requirements with IDs (FR-xx, NFR-xx), each labelled now, later or out of scope.
- `docs/domain-model.md`: entities, relationships and invariants.
- `docs/architecture.md`: once it exists, the single source of truth for the architecture.
- `docs/adr/`: architecture decision records, one per decision.
- `docs/implementation-plan.md`: milestones, tasks, definition of done, risks.
- `docs/way-of-working.md`: how we build together (slices, design sketches, local review, git rules).
- `docs/code-standards.md`: code standards and conventions (ADR-0021). Follow them in every slice. Key principles: highly structured, readable over concise, reuse deliberately (ask me when the duplication/complexity trade-off is unclear).
- `docs/codebase-map.md`: where things live in the code (created with the first code slice).
- `docs/STATUS.md`: where we are and what's next. Read it at the start of a session.
- `docs/open-questions.md`: everything still unresolved.

If a document doesn't exist yet, creating it is part of the current work.

## How to work with me

- **Ask before assuming.** If a requirement is ambiguous, ask. Don't silently pick an interpretation. Batch questions and list them in priority order.
- **Challenge me.** If an idea is bad, or isn't worth its effort, say so and propose an alternative.
- **Present options for real decisions.** Give 2–3 options with trade-offs and a recommendation, then wait for my choice.
- **Record decisions.** When I make a decision, write or update an ADR, and update the affected documents in the same step.
- **Prefer simplicity.** Lean toward flexibility only where a concrete requirement justifies it. For each abstraction, name the requirement it serves.
- **Label scope.** Mark everything as build now, design now / build later, or out of scope.
- **Verify, don't recall.** Check library features, platform support and licences against current sources, and cite them.

## Way of working for implementation (details: `docs/way-of-working.md`)

- **Build in slices** of ~300–400 changed lines (one concern, with tests), one slice open at a time.
- **Before any code, post a slice brief with a design sketch and wait for my approval.** The sketch covers file structure, types and their responsibilities, members vs non-member/static functions, signatures, data flow and the tests.
- **Work on a local branch and leave changes uncommitted.** Post a guided tour (where to start reading, call path, decisions made while coding, what you're unsure about) so I can review locally in my IDE.
- **Git (hard rules):** never commit unless I give permission for that specific task. Never push, open or merge PRs, delete branches or change anything on the remote without my explicit instruction. This applies to documentation changes too.
- **Stop and ask** if the work outgrows the brief, needs to deviate from an ADR or the architecture, adds a dependency, touches code outside the slice, or fails in a way you don't understand.
- **No subagents writing code** and no bulk refactors without my explicit go-ahead.
- **Keep `docs/codebase-map.md` current.** At each milestone close, list the areas I haven't reviewed recently and offer a tour. It's your responsibility that I don't lose touch with the codebase.

## Agents and skills (in `.claude/`)

- `tech-researcher`: use it for any decision that depends on current facts about technology. Run one per topic, in parallel when there are several. Results go to `docs/research/`.
- `architecture-reviewer`: run it on options, ADRs and the plan before asking me to approve them.
- `license-auditor`: run it whenever a dependency is proposed or added, and before a milestone is closed.
- Skill `adr`: use it to record every decision. Skill `checkpoint`: use it at the end of every session.

## Settled decisions (details in `docs/brief.md`)

- The database is the source of truth. Notes are Markdown text, internal to the app (stored in the database unless an ADR says otherwise), and can be exported as Markdown.
- v1 requires a connection, but is designed so offline use and sync can be added later.
- v1 has a normal editor behind an editor abstraction. Vim support comes later.
- Reminders come after v1. With end-to-end encryption (later), the server sees structure but not content, so note parsing runs on the client.
- The server is containerized and host-agnostic, and must be possible to host in the EU (GDPR).
- The server is offered as hosted SaaS only; only the clients are distributed (ADR-0001).
- The repository is public with all rights reserved (`LICENSE`, ADR-0024): never commit secrets, real user data, or personal or employer data.
- End-to-end encryption, when built, is opt-in per workspace subtree (ADR-0003).
- Auth: embedded ASP.NET Core Identity + OpenIddict, with real OIDC login already in the skeleton (ADR-0002).
- Client UI: Avalonia 12 (ADR-0006). Editor: CodeMirror 6 in Avalonia's NativeWebView, written in TypeScript behind a C# bridge; AvaloniaEdit is the fallback if Linux fails (ADR-0019). Server DB: PostgreSQL + EF Core 11 (ADR-0022; ADR-0008). API: REST + OpenAPI (ADR-0011).
- Notes link to todos through hidden anchor tokens with server-side occurrence tracking (ADR-0009). Commands use `%command` syntax, parsed on the client in C# (ADR-0010).
- Modular monolith: Contracts + implementation per module, schema per module, a host-owned unit of work for note saves (ADR-0016). Full decision list: `docs/adr/README.md`.

## Licensing rule (hard constraint)

Every dependency's licence must allow building the product with it and distributing the result, closed source, commercially. Strong copyleft such as GPL or AGPL in the distributed product fails. The server is not distributed (ADR-0001), but modified AGPL code may not run in it. LGPL, MPL and similar licences pass only if their conditions can be met without opening our code; state those conditions for each one. When you recommend a dependency, state its licence and why it passes. My own local customizations that are never distributed are exempt.

## Conventions

- **ADRs:** `docs/adr/NNNN-kebab-title.md`, with the sections Status, Context, Options considered, Decision and Consequences. Never rewrite an accepted ADR; supersede it with a new one.
- **Diagrams:** Mermaid inside the Markdown files.
- **Requirements:** refer to them by ID (e.g. "satisfies FR-07") in ADRs and plan tasks.
- **Writing:** concise. Prefer tables and lists over long prose in design documents.

## Code standards (details: `docs/code-standards.md`, ADR-0021)

- C# on .NET 11 (ADR-0022; upgrade to .NET 12+ before Nov 2028), with nullable reference types enabled and warnings treated as errors.
- Organize by domain: modules own their data and expose explicit interfaces, with no reaching into another module's internals. Each module should be extractable into a separate service later.
- Tests are written alongside features. The walking skeleton includes a CI pipeline that builds, tests and lints on every pull request and on `main` (ADR-0023: GitHub Flow, merge commits).
