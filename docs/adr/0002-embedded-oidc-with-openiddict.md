# 0002. Embedded OIDC server (ASP.NET Core Identity + OpenIddict), with real login in the skeleton

- Status: Accepted
- Date: 2026-12-02
- Requirements: FR-01, FR-02, FR-03, NFR-06, NFR-11
- Related: ADR-0001, docs/research/authentication.md

## Context
Native desktop and mobile clients need OAuth 2.0 / OIDC with PKCE and refresh tokens. ASP.NET Core Identity's built-in API endpoints issue proprietary tokens and are not a token server. The product starts single-user but must support many users and commercial SaaS. Encryption keys (later) must not depend on the login method.

## Options considered
### Option A: ASP.NET Core Identity + OpenIddict inside our server
- Pro: one container. Both are Apache-2.0. Standard OIDC. Passkeys come with .NET 10.
- Con: we operate the identity code ourselves. OpenIddict has one primary maintainer.
### Option B: Separate self-hosted IdP (Keycloak Apache-2.0, Zitadel AGPL-3.0)
- Pro: richer features (social login, MFA, admin UI).
- Con: one more service to run, secure and back up.
### Option C: External SaaS IdP (Auth0, Entra External ID)
- Pro: least to operate.
- Con: vendor dependency. EU data residency is unverified.
### Skeleton sub-option: dev stub user instead of real login
- Pro: a faster skeleton.
- Con: every endpoint and the client token handling would be retrofitted later.

## Decision
Option A, with real OIDC in the walking skeleton and one seeded account. Clients use a standard OIDC client library, so the IdP can be replaced by configuration.

## Consequences
- Positive: auth plumbing is proven end to end early. No extra service.
- Negative / accepted trade-offs: we own security-sensitive code. We depend on OpenIddict's maintenance.
- Follow-ups: the license-auditor confirms the OpenIddict and ASP.NET Core Identity licences (step 4). Users get an internal `UserId` independent of the IdP subject. Reserve empty key-material tables (NFR-11). Choose a client OIDC library (step 4).
- Revisit if: OpenIddict maintenance stalls, or SaaS needs enterprise SSO or social login beyond what OpenIddict comfortably provides.
