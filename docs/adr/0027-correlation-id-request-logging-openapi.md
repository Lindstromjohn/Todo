# 0027. W3C trace ID as correlation ID; allow-listed request logging; OpenAPI served in Development only

- Status: Accepted
- Date: 2026-12-08
- Requirements: NFR-07, NFR-13
- Related: ADR-0018, ADR-0011

## Context
ADR-0018 asks for JSON logs with a correlation ID per request, plus content-free logs. ADR-0011 makes the API REST with OpenAPI. Three implementation choices were open:
- **Which ID is the correlation ID.**
- **What a per-request log line may contain.** ASP.NET Core's built-in request lines log the full URL, query string included. Our `appsettings.json` happened to hide them, because it sets the `Microsoft.AspNetCore` categories to Warning.
- **Where the OpenAPI document is served.** The server is public SaaS.

## Options considered
### Correlation ID
- **W3C TraceId (chosen).** Created by ASP.NET Core per request, continued from an incoming `traceparent` header. The same ID OpenTelemetry uses in phase 3.
- **Own GUID header.** Familiar, but it becomes a second ID next to the TraceId once tracing arrives.
### Request logging
- **Allow-listed fields (chosen).** The built-in HttpLogging middleware logs method, path (no query), status code and duration only. Content-free by construction.
- **No request lines.** The fewest logs, but no per-request evidence for operations.
- **Built-in request lines plus a "no content in URLs" rule.** Richer logs, but safety depends on every future endpoint following the rule.
### OpenAPI
- **Development only (chosen).** The desktop client is generated from the document at build time.
- **Always.** Publishes the full API surface of the SaaS.

## Decision
The **W3C TraceId** is the correlation ID. It goes on every log line through the logging scope and is returned in the `X-Correlation-ID` response header. **Requests are logged with an allow-list of fields** (method, path, status, duration) and never include query strings, headers or bodies. The **OpenAPI document is served only in Development** (`/openapi/v1.json`).

## Consequences
- Positive:
  - one ID ties a client report to the server's log lines, and to traces later
  - request logging can't leak content, whatever future endpoints accept
  - tests prove both properties (`CorrelationIdTests`, `ContentFreeLoggingTests`)
- Negative / accepted trade-offs:
  - query parameters never appear in logs, so debugging relies on the path, status and correlation ID
  - the OpenAPI document isn't available on hosted servers
- Follow-ups:
  - 2a.3b adds the database check to `/health/ready`
  - the client slice generates its API client from the build-time document
  - phase 3 OpenTelemetry reuses the TraceId
  - path segments must hold ids only, never content; this is reviewed per endpoint
- Revisit if: debugging needs query values (then log selected, named, content-free parameters only), or the API becomes public for third parties.
