# 0010. Command syntax: `%command` with sigil arguments, parsed on the client in C#

- Status: Accepted
- Date: 2026-12-02
- Requirements: FR-26, FR-32, FR-38, NFR-02, NFR-11
- Related: ADR-0003, ADR-0009, docs/architecture-options.md D5

## Context
Inline commands create todos from notes, and the same input should work in quick capture. Parsing must never slow typing. It must run on the client, because the server can't read encrypted notes.

## Options considered
- **`%command` with sigils** (`#tag`, `#category:item`, `@workspace`, `key:value`) (chosen).
- **The brief's CLI-style flags** (`-d march 25`): ambiguous where a free-text date ends.
- **Markdown tasks become todos:** every checklist becomes todos, and there's no room for options.

## Decision
Syntax: `%todo text #tag @workspace due:2026-03-25T14:00`, at line start or after a list marker. Quick capture uses the same grammar. An unresolved `@`/`#` stays plain text, and `\@` escapes.

The parser:
- lives in a pure C# client library, `Notes.Syntax`
- re-parses only changed lines, debounced (~150 ms) in the background
- uses an `ICommandHandler` registry

The skeleton supports only `%todo <text>`.

## Consequences
- Positive: one parser and one mental model. Works under encryption.
- Negative / accepted trade-offs: with a web editor, a small JS anchor recognizer duplicates the anchor grammar (kept in sync by test vectors).
- Follow-ups: argument types (tags, workspace, due) in their feature milestones.
- Revisit if: users find sigils confusing in prose.
