# Status (updated 2026-12-08)

## Phase and step
**Phase 2 (walking skeleton).** 2a.1 and 2a.2 complete (PRs #1–#5). **Slice 2a.3a (server host basics)** built on `slice/2a.3a-host-basics`, uncommitted, awaiting the user's review.

## Slice 2a.3a (uncommitted)
- JSON console logs with W3C TraceId scopes; `X-Correlation-ID` response header; HttpLogging with allow-listed fields; `/health/live`, `/health/ready`; ProblemDetails + exception handler; OpenAPI (Development only). ADR-0027.
- Tests: 8 (health, correlation, request line, content-free ×2, OpenAPI ×2). Guard tests proven by mutation (logging the query turns them red). The placeholder `GET /` and `RootEndpointTests` are gone.
- Microsoft.AspNetCore.OpenApi 11.0.0 audited.
- The macOS CI job is ignored for now at the user's request (queue waits); it adds nothing until 2a.10.

## Next steps (in order)
1. The user reviews 2a.3a, commits, pushes, PR, merge.
2. 2a.3b: unit of work + database check in `/health/ready` (Npgsql, Testcontainers, PostgreSQL in CI).
3. 2a.4: module scaffolding.

## Notes for the next session
- The user is an experienced engineer but **new to C# and .NET**: explain .NET concepts when they first appear; the user likes to write small pieces (e.g. tests) with line-by-line guidance.
- The user wants to be heavily involved: one choice at a time (AskUserQuestion), test each step in the scratchpad first, never commit without permission.

## Blocked on / waiting for the user
- Review of and commit permission for 2a.3a.
