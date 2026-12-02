# 0011. REST/JSON API with OpenAPI, idempotent writes and a change feed

- Status: Accepted
- Date: 2026-12-02
- Requirements: FR-02, FR-64, NFR-09, NFR-10
- Related: ADR-0002, ADR-0005, docs/architecture-options.md D6, docs/dependencies.md

## Context
The API serves desktop, mobile, widgets and possibly a web client. Writes must be safe to retry, and concurrency must work on ciphertext.

## Options considered
- **REST + OpenAPI** (chosen): universal.
- **gRPC:** browser and widgets need extra work.
- **GraphQL:** a heavier server and custom concurrency.

## Decision
REST/JSON described by OpenAPI.
- **Write ordering:** every write carries a `client_mutation_id`. The server checks it first and replays the original response. It then checks `base_revision` and returns **409** on a mismatch.
- **Creates:** a create with an existing id returns 409. It never upserts.
- **Completion:** `complete`/`uncomplete` are idempotent commands with no revision check.
- **Endpoints:** `PUT /notes/{id}` carries the anchor set and new todos (ADR-0009). `GET /changes?since=` is the change feed.
- **Desktop OIDC:** `OpenIddict.Client.SystemIntegration` (Apache-2.0). Its Linux behaviour is tested in M2a.
- **Token storage:** behind `ITokenStore`. The library is not chosen yet.

## Consequences
- Positive: no false conflicts on retries. Ready for widgets and a web client.
- Negative / accepted trade-offs: mutation-id storage and retention.
- Follow-ups: choose and audit a token-storage library (or write thin OS wrappers).
- Revisit if: real-time needs outgrow server-sent events or SignalR notifications.
