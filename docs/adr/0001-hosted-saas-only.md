# 0001. Offer the server as hosted SaaS only

- Status: Accepted
- Date: 2026-12-02
- Requirements: NFR-06, NFR-08
- Related: docs/research/authentication.md

## Context
Licence obligations depend on whether the server is distributed. The brief allows a commercial launch but didn't say how the server reaches customers. Clients (desktop, mobile) are always distributed. AGPL's network clause (§13) applies to modified AGPL code that users interact with over a network, even when the code isn't distributed.

## Options considered
### Option A: Hosted SaaS only
- Pro: server-side dependencies are never distributed, so the choice of server components is wider. An unmodified AGPL service, such as an identity provider, running as a separate container is acceptable.
- Con: moving to self-hosting later means re-auditing server dependencies.
### Option B: SaaS and a self-hosted server
- Pro: reaches customers who need on-premises hosting.
- Con: every server dependency counts as distributed, which rules out AGPL and makes support harder.
### Option C: Undecided, assume the strictest case
- Pro: keeps both paths open.
- Con: rules out components we may never need to avoid.

## Decision
Option A. The server runs only as a service we host. Only the clients are distributed.

## Consequences
- Positive: server dependencies are judged by "not distributed" rules. Unmodified AGPL may run as a separate service.
- Negative / accepted trade-offs: no modified AGPL code in our server process, and AGPL code is never linked into our code. Offering self-hosting later triggers a full licence re-audit.
- Follow-ups: the license-auditor applies this rule (client = distributed, server = hosted).
- Revisit if: a customer or partner needs on-premises or self-hosted deployment.
