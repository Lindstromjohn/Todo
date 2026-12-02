# Which database for the server (and what that implies for a client-side local DB)?
Date researched: 2026-12-02

## Summary and recommendation

PostgreSQL (18.x current; PostgreSQL licence) accessed through EF Core 10 (LTS, MIT) and Npgsql (PostgreSQL licence) is the best fit. It has recursive CTEs and `ltree` for both hierarchies, `jsonb` and `bytea` for opaque E2EE fields, built-in full-text search, native `xmin`/logical-decoding primitives for a later change feed, and managed offerings at several EU providers, so it stays host-agnostic. SQLite on the server (Litestream) is the simplest to run, but it caps the design at a single writer node and one host. That conflicts with multi-user, commercial use and managed EU hosting. SQL Server also works well technically, but it adds licence cost and ties you to Microsoft or paid EU options, with no gain for this model. Document DBs (MongoDB, RavenDB, Marten-on-Postgres) fit the relational, transactional, hierarchical model worse, and two of them carry licence risk. Use SQLite only on the client later (Microsoft.Data.Sqlite, optionally SQLCipher). That implies keeping the data model and IDs portable between Postgres and SQLite: client-generated UUIDs, no Postgres-only types in the sync-facing schema.

Suggested companion choices (for the ADR, not decided here):
- **Migrations:** EF Core migrations, with SQL migration bundles (`dotnet ef migrations bundle`) or generated idempotent scripts applied in the container. Use raw SQL inside migrations for `ltree` and FTS.
- **IDs:** UUIDv7, generated client-side or server-side. Npgsql 10 translates `Guid.CreateVersion7()`.
- **Sync log:** a per-user monotonically increasing `change_seq` or `row_version` column written in the same transaction, plus tombstones.

## Comparison table

| Criterion | PostgreSQL | SQLite (server, Litestream) | SQL Server | MongoDB (not in brief) | RavenDB (not in brief) | Marten on Postgres (not in brief) |
|---|---|---|---|---|---|---|
| Fit for the data model | Excellent (relational, transactional, rich types) | Good for one node, poor beyond | Excellent | Weak: relational links and subtree queries are awkward | Moderate: documents plus indexes | Moderate: documents in `jsonb`, plus the Postgres underneath |
| Current version | PostgreSQL 18.7 (Nov 2026); 19 in RC | Engine always current; Litestream 0.5.x (format changed from 0.3, so old WAL segments cannot be restored) | SQL Server 2025 (17.x) | Server 8.x (not verified) | 7.2.x (per NuGet) | Marten 9.64.0 (29 Nov 2026); 10.0 RC |
| .NET provider | Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3 (10 Jul 2026); 11.0 prereleases | Microsoft.EntityFrameworkCore.Sqlite (Microsoft) | Microsoft.EntityFrameworkCore.SqlServer (Microsoft) | MongoDB EF Core provider (EF 8, 9, 10) or the native driver | RavenDB.Client | Marten (own API, not EF) |
| Hierarchy support | Recursive CTEs; `ltree` (trusted contrib module, GiST index, `@>` and `<@` operators); closure tables | Recursive CTEs only; closure or materialized path tables by hand | Recursive CTEs; `hierarchyid` (with the Microsoft `...SqlServer.HierarchyId` EF package; its licence needs checking on the package page); closure tables | `$graphLookup`, materialized path or parent references | Manual (path or parent references) | As Postgres, but through JSON documents |
| Row versions and change log | `xmin`, your own `bigint` sequence, logical decoding, triggers | Own column and triggers; no database-generated concurrency tokens in EF | `rowversion`, Change Tracking (also in Express), temporal tables | Change streams (need replica set) | Built-in revisions and change vector, but Community caps revisions (2 revisions, 45 days) | Event store, so a sequence per stream |
| Opaque blobs for E2EE | `bytea`, fine | `BLOB`, fine | `varbinary(max)`, fine | Binary, fine | Attachments or binary | `bytea` inside jsonb is awkward |
| Full-text search | Built-in `tsvector` and GIN (`pg_trgm` for fuzzy), good language support | FTS5 | Full-text in all editions including Express | Atlas Search (cloud only) or text indexes | Lucene-based | As Postgres |
| GDPR erasure incl. backups | Row delete plus backup expiry; PITR retention must be bounded; per-user key crypto-shredding is a design option | Single file: simple to purge, but the Litestream replica holds old generations (retention setting) | Same as Postgres | Same | Same | Event store is append-only; erasure needs special handling (events must be rewritten or encrypted per user) |
| Containerized | Official images, trivially | Embedded in the app container; needs a persistent volume | Official Linux image (Express or Standard via `MSSQL_PID`) | Official image | Official image | Same as Postgres |
| EU managed offerings | Scaleway, OVHcloud (Frankfurt, Gravelines, Strasbourg, Paris, Warsaw), IONOS (PG 14-16), Aiven, AWS/Azure/GCP EU regions. Hetzner has none | None (self-run on a VM or volume) | Azure SQL (EU regions), AWS RDS; few EU-native | MongoDB Atlas EU regions; EU-native are rare | RavenDB Cloud | As Postgres |
| Multi-user and scale-out | Mature (replicas, pooling, row-level security) | Single writer; no horizontal scale | Mature | Mature | Mature | Mature |
| Licence of the engine | PostgreSQL licence (permissive) | Public domain | Proprietary; Express is free to use in production within limits | SSPL (server) | AGPLv3 server, or a commercial licence | Engine as Postgres; Marten MIT |
| Licence of the .NET packages | Npgsql: PostgreSQL licence; EF Core: MIT | Microsoft.Data.Sqlite and EF Core: MIT (Microsoft); SQLitePCLRaw bundle licence not verified | Microsoft.Data.SqlClient and EF Core SqlServer: MIT (Microsoft; not re-verified here) | Mongo EF provider: Apache 2.0 with MIT parts | Client MIT | MIT |
| Passes the licensing rule | Pass | Pass | Conditional (EULA and cost) | Server fails or needs scrutiny if distributed; fine only as a hosted service we run | Server AGPL fails if distributed; the Community licence is a separate commercial EULA | Pass |
| Adoption effort in C# | Low (EF Core + Npgsql, same as any EF project) | Low | Low | Medium to high (different query model, no migrations in the EF provider) | High | Medium (new API and a concept shift) |

## Candidate notes

### PostgreSQL (recommended)
- **Version:** 18.7 is the latest 18.x minor I found (announced with 19 RC2, Nov 2026). Treat the exact date as unconfirmed. Annual major releases, 5-year support per major.
- **EF Core:** EF Core 10 is LTS, supported to 10 Nov 2028. Npgsql EF provider 10.0.3 was published 10 Jul 2026 (PG18 support, JSON complex types, UUIDv7 translation). EF Core 11 is in preview (11.0 prereleases exist for the provider).
- **Hierarchies:** two options.
  - Recursive CTEs, with `parent_id` plus an index. This works everywhere, including SQLite, which keeps client and server queries the same.
  - `ltree` is a trusted contrib extension (installable without superuser), with GiST indexes and `@>` and `<@` operators. Managed providers typically allow it, but check each provider's extension list. EF mapping needs the Npgsql `LTree` type.
  - Recommendation for the ADR: store `parent_id` as the source of truth and use recursive CTEs first. Add `ltree` or a closure table only if measurements justify it. Tree depth and size for one user are small.
- **Sync and versions:** add your own `change_seq` (bigint, per user or global) set in the same transaction as the write, plus `deleted_at` tombstones. Postgres `xmin` is a poor sync token (wraps, and resets on dump/restore). Logical decoding is available for later fan-out.
- **E2EE:** `bytea` columns or `jsonb` envelope. The server sees structure columns (IDs, parent, deadline, completed) in plaintext columns, and content columns as blobs. This works unchanged.
- **FTS:** `tsvector` with GIN, applicable only to plaintext fields. With E2EE this must move to the client, so do not make server FTS load-bearing. Keep it as an optional, removable feature.
- **Hosting:** official container; managed at Scaleway, OVHcloud, IONOS (PG 14-16 at last report, so check the version supported), Aiven, plus hyperscaler EU regions. Hetzner has no managed Postgres (self-run container only). Provider details come from vendor-comparison blogs and should be rechecked against provider pages before choosing.
- **Sharp edges:** one more service to run in dev (use a container; Testcontainers for tests); Npgsql treats `DateTime` strictly (use UTC `timestamptz`); managed offerings pin an older major.

### SQLite on the server (Litestream)
- **What:** embedded DB with continuous WAL replication to object storage (Apache 2.0). Litestream 0.5 is actively developed. The 0.5 format cannot restore from old 0.3.x segments. LiteFS (multi-node read replicas) appears deprioritized: LiteFS Cloud was shut down in 2024, and I found no formal deprecation of LiteFS itself.
- **Pro:** zero ops, the same engine as a later client DB, trivial tests, one file per deployment.
- **Con:** single writer on a single host (replication is backup and restore, not HA). Failover means downtime or restore. Managed hosting is not possible beyond "a VM with a disk". Multi-user commercial scale-out is blocked, and a later move to Postgres would be a migration project.
- **EF Core limits:** no schemas, no sequences, no database-generated concurrency tokens, no native `DateTimeOffset` or `TimeSpan` ordering, and many migration operations need table rebuilds. The EF migrations lock uses a table and can be left abandoned after a crash.
- **GDPR:** a point in its favour for a per-user file design, but backups and replica generations must be pruned deliberately.
- **Verdict:** fine for a throwaway spike or the walking skeleton only if we are certain we will migrate. Not recommended as the production server DB.

### SQL Server
- **Version:** SQL Server 2025 (17.x). Express edition is free for production use within limits: 1 socket or 4 cores, 1,410 MB buffer pool, 50 GB per database (from the Microsoft editions page, updated Nov 2026). Standard and Enterprise are per-core or CAL licensed.
- **Features:** `hierarchyid`, recursive CTEs, native JSON and vector types, Change Tracking in all editions, full-text search in all editions including Express, `rowversion` for concurrency (EF supports it natively).
- **EF Core:** Microsoft.EntityFrameworkCore.SqlServer ships with EF Core (MIT). The `json` type is used only at compatibility level 170 and above, or with `UseAzureSql`.
- **Cons for us:** the engine is proprietary and has a per-core cost beyond Express. Managed EU offerings are mainly Azure SQL and AWS RDS, which makes "host-agnostic" harder. Express's 1.4 GB buffer pool is tight for a multi-user commercial product. Users who might self-host need an acceptable EULA. Check the redistribution terms before shipping it inside a distributed product.
- **Verdict:** technically sound and the best-supported in .NET, but no requirement here that Postgres fails. Cost and hosting constraints argue against it.

### MongoDB (document DB, not in brief)
- The server is SSPL, which is not an OSI open-source licence. It would be a hosted dependency we run ourselves (not distributed to users), but it restricts offering it as a service and raises procurement questions. Check with the licence-auditor before any use.
- The EF Core provider (Apache 2.0 with MIT parts) supports EF Core 8, 9 and 10. It does not support migrations or keyless entities, and the roadmap still lists joins/includes and GroupBy. `SaveChanges` is transactional, but transactions require a replica set.
- Poor fit: todo links, workspace and todo trees, tags and views are relational. A note and its todo links in one transaction needs multi-document transactions.
- **FerretDB 2.0** (Apache 2.0) offers the Mongo API over Postgres with Microsoft's DocumentDB extension (MIT per a secondary source). It avoids SSPL but adds a layer and gains nothing over using Postgres directly.

### RavenDB (document DB, not in brief)
- Server is AGPLv3 or a commercial licence. The free Community licence is a separate EULA, and its limits conflict across sources (60 cores or 3 cores; renewal yearly or every 6 months; revision limits of 2 revisions or 45 days). Client API is MIT. AGPL server is fine only as an unmodified separate service we host, but the Community EULA limits and renewal terms need legal reading.
- Good .NET integration and ACID transactions, with built-in revisions and subscriptions that suit sync. The limits and licence, plus EF-incompatible API, make it a poor match.

### Marten on PostgreSQL (document and event store, not in brief)
- MIT, 9.64.0 (29 Nov 2026), targets .NET 9 and 10, PostgreSQL 13+. It gives document-style storage on `jsonb` with transactional guarantees.
- Fits event-sourced designs. This project is not event-sourced, and an append-only event store complicates GDPR erasure. It does not replace the need for relational hierarchy queries. Not recommended unless the team wants event sourcing (no requirement says so).

### CockroachDB (brief mention)
- Distributed Postgres-compatible. Since Nov 2024 it has no open-source Core edition. It uses an Enterprise licence that is free only for businesses under US$10M annual revenue (self-attested, with telemetry on the free tier). It fails the licensing rule as a commercial dependency and brings operational complexity we do not need.

### .NET data access and migrations tooling

| Tool | Licence | Notes |
|---|---|---|
| EF Core 10 (+ Npgsql provider) | MIT (EF Core); PostgreSQL licence (Npgsql) | LTS to Nov 2028. Migrations, bundles, idempotent scripts, migration locking since EF9. Best fit with modular monolith: one `DbContext` per module with its own schema and migration history table. |
| Dapper (alternative for hot queries) | Apache 2.0 (not re-verified) | Use beside EF for recursive CTE queries if LINQ is awkward. Optional. |
| DbUp | MIT (verified on repo page) | SQL scripts run in order. Supports Postgres, SQL Server, SQLite. Simple but you hand-write all SQL. |
| Grate | MIT (verified, LICENSE file) | Roundhouse-style SQL-file migrator. |
| Flyway | Community edition free; I could not confirm the licence file. A Redgate post claims Apache 2.0 for the engine. | Java-based, adds a JVM or container to the pipeline. Needs licence-auditor review. |
| Npgsql EF + raw SQL in migrations | as above | Needed for `ltree`, GIN FTS, triggers for change log. |

Recommendation: stay with EF Core migrations (one context per module). Mixing a second tool adds cost with no named requirement. The client-side local DB, if added, will use EF Core SQLite or `Microsoft.Data.Sqlite` with its own migrations. EF migration scripts are provider-specific, so server and client need separate migration sets, with a shared model where possible.

## Client-side local DB implications (offline later; design now, build later)

- **Engine:** SQLite via Microsoft.Data.Sqlite (Microsoft) is the natural choice on Linux, Windows, macOS, Android and iOS. SQLCipher (the `SQLitePCLRaw.bundle_e_sqlcipher` package, an unofficial open-source build, or Zetetic's official builds) can encrypt the file at rest. I could not verify the SQLCipher or SQLitePCLRaw licence text, so the licence-auditor must check that before adoption. Do not mix SQLitePCLRaw bundles; use `Microsoft.Data.Sqlite.Core` with the chosen bundle.
- **Schema portability:** SQLite has no native `DateTimeOffset` ordering, no native decimal, no schemas or sequences. Keep sync-facing entities simple: GUID (UUIDv7) IDs, UTC timestamps, `bigint` versions, byte-array or text blobs.
- **Sync design now:** client-generated IDs; `change_seq` and tombstones on every synced table; `updated_at`/`version` per row for conflict detection; an idempotent push/pull API. These requirements are independent of which server DB is chosen.
- **Search:** client-side FTS5 is available in SQLite, which matches the E2EE rule that search must run on the client.
- **Hierarchies:** recursive CTEs work in SQLite, so the same query design works on both sides. `ltree` and `hierarchyid` do not, which is a reason to prefer `parent_id` plus CTEs as the canonical model.
- **Not needed in v1:** v1 is online-only, so do not build the local DB or sync yet. Only the ID, version and change-log columns are built now.

## Licence check

| Item | Result | Reason and conditions |
|---|---|---|
| PostgreSQL server | Pass | [PostgreSQL Licence](https://www.postgresql.org/about/licence/): permissive, BSD/MIT-style. Our service only connects to it, so nothing is linked in. |
| Npgsql, Npgsql EF provider | Pass | PostgreSQL licence ([LICENSE](https://github.com/npgsql/npgsql/blob/main/LICENSE), "Copyright 2002-2026, Npgsql"); permissive, closed-source distribution allowed. |
| EF Core, Microsoft.Data.Sqlite, SqlClient | Pass (not re-opened in this research except as stated) | MIT per Microsoft. The licence-auditor should confirm each package's licence expression at adoption. |
| SQLite engine | Pass | Public domain. |
| SQLCipher and SQLitePCLRaw bundles | Unverified | Needs the licence-auditor, as the SQLCipher community edition has its own BSD-style terms with attribution conditions (from memory; not verified here). |
| Litestream | Pass | [Apache 2.0](https://github.com/benbjohnson/litestream/blob/main/LICENSE). Separate process, only used for backup. |
| SQL Server | Conditional | Proprietary EULA. Express is free for production within its limits; Standard needs paid licences. Redistribution inside a shipped product must be checked. |
| MongoDB server | Conditional / likely fail if distributed | SSPL; acceptable only as a service we operate, and still needs a legal read. Mongo EF provider: Apache 2.0 with MIT parts (passes). |
| RavenDB server | Conditional / likely fail if distributed | AGPLv3 or commercial/Community EULA with limits. Client: MIT. |
| Marten | Pass | MIT ([NuGet page](https://www.nuget.org/packages/Marten)). |
| FerretDB 2.0 | Pass | Apache 2.0 per secondary sources. |
| CockroachDB | Fail | Proprietary Enterprise licence, free only below US$10M revenue. |
| DbUp, Grate | Pass | MIT (verified). |
| Flyway | Unverified | Community edition is free, but the licence terms were not confirmed from a primary source. |

Note on E2EE and GDPR: whichever DB is used, the licence rule only restricts what we ship. If self-hosters receive the Postgres container image, the PostgreSQL licence permits it.

## Open risks and unknowns

- **GDPR erasure in backups:** the EDPB 2025 enforcement report names backup deletion as an unresolved issue and asks for guidance; no authoritative rule exists. Options: bounded backup retention (for example 30 days) plus a documented policy, and a re-apply-erasures-after-restore job. Crypto-shredding with per-user keys fits the E2EE roadmap, but I found no regulator guidance endorsing it. Needs a legal opinion.
- **`ltree` on managed providers:** extension availability not verified per provider. The design should not depend on it.
- **Provider facts (EU managed Postgres, versions, pricing)** come from comparison blogs, partly written by a competitor. Re-verify against the provider sites before the hosting decision.
- **IONOS** reportedly offers PG 14-16 only, which may be older than our target version.
- **Exact current version/date of PostgreSQL 18.x and of EF Core 11:** the PG 18.7 date is not confirmed on a primary page. EF Core 11 exists as preview. Use the LTS .NET 10 line for the walking skeleton.
- **Not verified here:** MongoDB server current version; Microsoft.Data.Sqlite 10 version; licence texts for EF Core, SqlClient, SQLitePCLRaw and SQLCipher; Dapper licence; whether `Microsoft.EntityFrameworkCore.SqlServer.HierarchyId` is MIT (a third-party index says so).
- **Sync log design:** a global sequence can have gaps and visibility problems under concurrent transactions (a sequence value may commit after a higher one). Needs a design (per-user sequence under a row lock, or a reader that tolerates gaps). Decide in the sync ADR.
- **Row-level security / multi-tenancy:** Postgres RLS is available, but we have not evaluated whether to use it. Defer to the sharing design.

## Sources

- [Npgsql EF Core provider on NuGet (10.0.3)](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL)
- [Npgsql EF Core 10.0 release notes](https://www.npgsql.org/efcore/release-notes/10.0.html)
- [Npgsql licence file](https://raw.githubusercontent.com/npgsql/npgsql/main/LICENSE)
- [PostgreSQL 18.6 release notes](https://www.postgresql.org/docs/18/release-18-6.html)
- [PostgreSQL 18.7 release notes](https://www.postgresql.org/docs/18/release-18-7.html)
- [PostgreSQL ltree documentation](https://www.postgresql.org/docs/current/ltree.html)
- [EF Core 10 what's new](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew)
- [EF Core SQLite provider limitations](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations)
- [Litestream v0.5.0 announcement](https://fly.io/blog/litestream-v050-is-here/)
- [Hold off on Litestream 0.5.0 (format caveat)](https://mtlynch.io/notes/hold-off-on-litestream-0.5.0/)
- [LiteFS status discussion](https://community.fly.io/t/what-is-the-status-of-litefs/23883/4)
- [Litestream licence](https://raw.githubusercontent.com/benbjohnson/litestream/main/LICENSE)
- [SQL Server 2025 editions and limits](https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2025)
- [Microsoft.EntityFrameworkCore.SqlServer.HierarchyId on NuGet](https://www.nuget.org/packages/microsoft.entityframeworkcore.sqlserver.hierarchyid)
- [MongoDB EF Core provider repository](https://github.com/mongodb/mongo-efcore-provider)
- [MongoDB EF Core provider licence](https://raw.githubusercontent.com/mongodb/mongo-efcore-provider/main/LICENSE.md)
- [FerretDB 2.0 (The New Stack)](https://thenewstack.io/ferretdb-2-0-open-source-mongodb-alternative-with-postgresql-power/)
- [RavenDB licensing overview](https://docs.ravendb.net/licensing/overview)
- [RavenDB commercial licence EULA](https://ravendb.net/legal/ravendb/commercial-license-eula)
- [Marten repository](https://github.com/JasperFx/marten)
- [Marten on NuGet](https://www.nuget.org/packages/Marten)
- [CockroachDB licence change (SD Times)](https://sdtimes.com/os/cockroachdb-retires-self-hosted-core-offering-makes-enterprise-version-free-for-companies-under-10m-in-annual-revenue/)
- [DbUp repository](https://github.com/DbUp/DbUp)
- [Grate licence](https://raw.githubusercontent.com/erikbra/grate/main/LICENSE)
- [Redgate on Flyway open source](https://www.red-gate.com/blog/the-flyway-engine-oss-open-source-software-and-redgate)
- [Best managed Postgres providers in Europe (Sliplane, vendor blog)](https://sliplane.io/blog/best-managed-postgres-providers-europe)
- [OVHcloud Databases for PostgreSQL](https://www.ovhcloud.com/en-gb/public-cloud/postgresql/)
- [EDPB 2025 CEF report on the right to erasure](https://www.edpb.europa.eu/system/files/2026-02/edpb_cef-report_2025_right-to-erasure_en.pdf)
- [SQLite encryption with Microsoft.Data.Sqlite](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/encryption)
- [SQLitePCLRaw.bundle_e_sqlcipher on NuGet](https://www.nuget.org/packages/SQLitePCLRaw.bundle_e_sqlcipher)
