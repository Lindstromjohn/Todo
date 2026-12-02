# 0018. Minimal operational basics in the walking skeleton

- Status: Accepted
- Date: 2026-12-02
- Requirements: NFR-07, NFR-08, NFR-12, NFR-13
- Related: docs/architecture-options.md D12, docs/dependencies.md

## Context
Retrofitting logging, health checks and migrations later is costly. Full observability now would slow the skeleton.

## Options considered
- **Minimal now** (chosen).
- **Full observability now.**
- **Nothing until phase 3.**

## Decision
The skeleton includes:
- JSON logs to stdout (built-in, no dependency), with a correlation ID per request
- `/health/live` and `/health/ready`
- an EF migration bundle run as a separate step before the app starts
- a content-free logging rule, enforced: EF sensitive-data logging off, no request-body logging, payload-free exceptions, and a test that fails if a known payload marker appears in logs
- a CI licence gate over the NuGet and npm lockfiles that fails on non-permissive licences or maintenance-fee agreements and generates a notices file

OpenTelemetry and a log backend come in phase 3.

## Consequences
- Positive: no retrofit. GDPR logging rule enforced from day one.
- Negative / accepted trade-offs: about a day of extra skeleton work.
- Revisit if: phase 3 picks a platform needing a different log format.
