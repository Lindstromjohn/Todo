# 0008. PostgreSQL with EF Core 10 and Npgsql 10.x

- Status: Accepted (version numbers superseded by 0022: EF Core 11 + Npgsql 11.x)
- Date: 2026-12-02
- Requirements: FR-01, FR-10, FR-24, FR-50, NFR-01, NFR-07, NFR-08, NFR-09
- Related: docs/research/database.md, docs/architecture-options.md D3

## Context
The database is the source of truth, and note text lives in it. We need two hierarchies, full-text search for plain subtrees, a change log, managed EU hosting, and multi-user scale later.

## Options considered
- **PostgreSQL** (PostgreSQL licence): recursive CTEs, built-in full-text search, many managed EU hosts.
- **SQLite on the server:** single writer, single host, no managed hosting.
- **SQL Server:** paid beyond Express. EU hosting mostly on Azure/AWS.

## Decision
PostgreSQL 18 via EF Core 10 (LTS) and Npgsql 10.x (the line matching EF Core 10). One schema and one migration set per module. Hierarchies use `parent_id` only, with no Postgres-only types in sync-facing tables, so a client SQLite cache stays possible.

## Consequences
- Positive: portable across hosts. One transaction covers a note and its links.
- Negative / accepted trade-offs: a database server to operate.
- Follow-ups: indexes and keyset pagination for 50,000-todo views (NFR-01). A seeded performance data set in M2.
- Revisit if: hosting constraints rule out managed Postgres.
