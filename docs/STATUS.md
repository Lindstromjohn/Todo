# Status (updated 2026-12-08)

## Phase and step
**Phase 2 (walking skeleton).** 2a.1, 2a.2, 2a.3a merged (PRs #1–#6). **Slice 2a.3b (unit of work + database readiness)** built on `slice/2a.3b-unit-of-work`, uncommitted, awaiting the user's review. It completes task 2a.3.

## Slice 2a.3b (uncommitted)
- `Database/`: one `NpgsqlDataSource` (Npgsql 11.0.0); `ConnectionStrings:TodoApp` required at startup (`EnsureDatabaseConfigured`); `DatabaseHealthCheck` (SELECT 1) tagged `ready`.
- `Transactions/`: scoped `UnitOfWork` (one connection + transaction), `UnitOfWorkFilter` (commit on 2xx results before the response is written, else roll back; exceptions roll back via dispose), `.WithUnitOfWork()`.
- Tests: 22 in the host tests (8 IsSuccess cases, 3 real-PostgreSQL commit/rollback, readiness up/down, startup without config). One Testcontainers PostgreSQL per run, image `postgres:18.7-trixie` pinned by digest. Commit rule proven by mutation.
- Licences: `PostgreSQL` added to the allow-list (user decision); Npgsql and Testcontainers (+12 MIT transitives) audited.
- Running the server locally now needs `ConnectionStrings__TodoApp` (docker compose comes in 2a.12).

## Next steps (in order)
1. The user reviews 2a.3b, commits, pushes, PR, merge.
2. 2a.4: module scaffolding (Contracts + implementation per module, schema + migrations per module, how module DbContexts join the unit of work, architecture tests).

## Notes for the next session
- The user is an experienced engineer but **new to C# and .NET**: explain .NET concepts when they first appear; the user likes to write small pieces (e.g. tests) with line-by-line guidance.
- The user wants to be heavily involved: one choice at a time (AskUserQuestion), test each step in the scratchpad first, never commit without permission.

## Blocked on / waiting for the user
- Review of and commit permission for 2a.3b.
