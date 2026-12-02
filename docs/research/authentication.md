# Authentication and identity for the server and native clients
Date researched: 2026-12-02

## Summary and recommendation

The real choice is between ASP.NET Core Identity plus OpenIddict (embedded in our server, Apache-2.0, no per-user cost) and an external or separate IdP (Keycloak, Zitadel, Auth0 and others). The built-in Identity API endpoints are not suitable as the long-term answer for native clients: Microsoft says they issue non-standard (non-JWT) tokens and are "not intended to be a full-featured identity service provider or token server". For a walking skeleton, the simplest path that does not paint us into a corner is ASP.NET Core Identity (user store, passwords, passkeys on .NET 10) with OpenIddict as the OIDC/OAuth server (authorization code + PKCE, refresh tokens). Clients and API then speak standard OIDC, so the IdP can later be swapped for Keycloak or a SaaS IdP by changing configuration. Keep E2EE key material fully separate from login (see below). Duende is a fair alternative if paid or Community Edition terms fit, but it adds licence conditions we can avoid. This is a recommendation only; the decision belongs to the main session and user.

## Comparison table

| Candidate | What it is | Version / activity (verified 2026-12) | Licence | Passes licensing rule? | Effort in C# | Main sharp edges |
|---|---|---|---|---|---|---|
| ASP.NET Core Identity + built-in Identity API (`MapIdentityApi`) | User store, password hashing, 2FA, passkeys (.NET 10); simple token/cookie endpoints | Ships with .NET; passkey support added in .NET 10 (new `AspNetUserPasskeys` table) | MIT (part of ASP.NET Core; not re-verified here) | Pass | Very low | Custom opaque tokens, not JWT, not OIDC, no PKCE flow; docs say not a token server. Fine for a throwaway skeleton only |
| ASP.NET Core Identity + OpenIddict | Identity for users; OpenIddict is an OIDC/OAuth 2 server/client/validation library embedded in our app | OpenIddict 7.5.0 on NuGet (7.0 released 2025-07); 5.3k GitHub stars; one primary maintainer (Kevin Chalet), many sponsors | Apache-2.0 ([LICENSE](https://raw.githubusercontent.com/openiddict/openiddict-core/dev/LICENSE.md)) | Pass | Medium (we write login/consent UI, token endpoint config, key rotation, client registration) | Bus factor of one; no admin UI; we own security patching; no SAML |
| Duende IdentityServer | Commercial OIDC/OAuth framework for ASP.NET Core | Actively maintained; v7 docs current | Commercial. Production use needs a paid licence; dev/test free. Community Edition free for for-profits with projected revenue under $1M and access to under $3M capital, or non-profits with budget under $1M; self-host only, not for redistribution | Conditional: passes if a licence is held (paid or Community). Not strong copyleft, but a licence fee/eligibility is a business dependency | Medium (similar to OpenIddict, plus licence key) | Licence cost scales with connected applications; eligibility ends as revenue grows; redistribution of the IdP to customers needs separate licence. Paid prices not verified (see risks) |
| Keycloak | Full IdP server (Java), admin UI, social login, MFA, passkeys, SCIM | 26.8.1 (Oct 2026); monthly-ish releases; 38k stars; CNCF-associated | Apache-2.0 ([repo](https://github.com/keycloak/keycloak)) | Pass | Low code, high ops (JVM service, database, upgrades, realm config) | Heavy for a single user; extra service to run in every deployment; Java |
| Zitadel | Identity platform (Go), multi-tenant, OIDC/SAML, passkeys | v4 GA; active | Core, Console, Login: AGPL-3.0 since v3; protos and SDKs Apache-2.0 ([FAQ](https://help.zitadel.com/zitadel-licensing-faqs)) | Conditional. Running it unmodified as a separate service and talking OIDC over HTTP is, per Zitadel's own FAQ, generally not a derivative work. We must not modify it, nor bundle it in a distributed product without legal review. Client-side we use only standard OIDC | Low code, medium ops | AGPL obligations if we patch it; if we ship it to customers who self-host, we are "distributing" it; get legal advice or a commercial licence |
| authentik | Identity provider (Python), flows, MFA | Active | Core MIT; some features under a separate enterprise licence; docs also CC BY-SA 4.0 ([repo](https://github.com/goauthentik/authentik)) | Pass for MIT core (enterprise-licensed code must not be used without a licence; a community discussion asks whether the enterprise folder affects vanilla installs, unanswered in results) | Low code, medium ops | Aimed at homelab/enterprise SSO, less at B2C app embedding; MFA/conditional access listed as Enterprise features on pricing page |
| External SaaS: Auth0 | Hosted CIAM | Free plan up to 25,000 external MAU (pricing page); paid B2C from about $35/month per one third-party source, unverified | Proprietary SaaS terms | Pass as a service (no code distributed), but vendor lock-in and data processing agreement needed | Low | EU data residency and pricing must be checked; cost grows with users; Auth0 is a US company (Okta) |
| External SaaS: Microsoft Entra External ID | Hosted CIAM | Basic tier first 50,000 MAU free (Microsoft pricing page) | Proprietary SaaS terms | Pass as a service | Low to medium | Weaker fit for non-Microsoft, consumer-style flows; EU tenant location must be confirmed |
| Not in brief: Logto | Open-source identity (Node/TypeScript), OIDC/OAuth 2.1 | Active | MPL-2.0 core (per Logto's pricing page and third-party listings; repo LICENSE not opened) | Conditional pass: MPL is file-level copyleft; unmodified use as a separate service imposes nothing on our code; modifications to Logto files must be published | Low code, medium ops | Another runtime (Node); smaller ecosystem than Keycloak |
| Not in brief: Ory Hydra / Kratos | Hydra = OAuth2/OIDC server, Kratos = identity management (Go) | Active | Believed Apache-2.0 but NOT verified in this research; SAML/SCIM are in commercial Ory Enterprise License | Unverified | Medium | Hydra delegates login/consent UI to us; two services |

## Candidate notes

### ASP.NET Core Identity and its Identity API
- Identity gives users, hashing, lockout, 2FA, email confirmation and (new in .NET 10) passkey registration and sign-in, scoped to authentication only ([passkeys doc](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/passkeys)).
- `MapIdentityApi` offers `/register`, `/login`, `/refresh` etc. Tokens are custom, "aren't standard JSON Web Tokens", and refresh token lifetime is configurable via `BearerTokenOptions` ([doc](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization)).
- It fits a first throwaway slice, but standard OIDC for desktop/mobile (system browser, PKCE, loopback or custom-scheme redirect) is not provided. Using it first would mean replacing the client login code later.

### OpenIddict
- Embedded, Apache-2.0, supports authorization code + PKCE, refresh tokens (rotation), device flow, introspection, token validation in the API. Integrates with Identity via `OpenIddict.AspNetCore` and EF Core stores.
- Because the server stays inside our monolith, there is no extra service to deploy, which matches "containerized, host-agnostic".
- Risks: single main maintainer, and we are responsible for login UI, key management, security hardening. No admin UI.
- Clients: use a standard OIDC client library (for example `IdentityModel.OidcClient`, licence not verified here) against the discovery document, which keeps the IdP replaceable.

### Duende IdentityServer
- Technically the most mature .NET option, with first-party BFF and support. Production use requires a licence. Community Edition: for-profit with projected annual gross revenue under $1M and under $3M capital access, or non-profit under $1M budget ([Community Edition page](https://duendesoftware.com/products/communityedition)); self-hosting only, not for redistribution.
- Fine for a personal single-user phase, but the project's commercial intent means a licence cost or an exit migration later. Redistribution licence applies only if we ship the IdP to customers.

### Keycloak
- Apache-2.0, strong feature set (admin UI, brokering, WebAuthn/passkeys, SCIM, MFA). Very large community.
- Operationally heavy (JVM, own database, realm migrations) for a single-user start. Good candidate for the "later, multi-user/SaaS" stage, or for customers that self-host and want their own IdP.
- No licence burden for us when run unmodified or modified (Apache).

### Zitadel
- Modern, Go single binary, multi-tenancy built in, good fit for SaaS. Switched Apache-2.0 to AGPL-3.0 at v3; SDKs and protos stay Apache-2.0.
- AGPL question: Zitadel's FAQ says unmodified distributions are generally permissible and HTTP-based communication "likely indicate[s] separate applications"; generated clients do not need to be AGPL. This is the vendor's non-legal statement, and the wording is hedged. Running unmodified as our own hosted separate service, we would meet AGPL by offering source of Zitadel only if we modified it. Risk rises if we ship Zitadel inside a distributed bundle (for example a self-host package for customers). A commercial licence exists as a fallback.

### authentik
- MIT core with enterprise-licence features; the pricing page lists MFA, conditional access and audit logging as Enterprise-tier items. Better suited to workforce SSO than embedded consumer auth. Lower priority.

### Auth0 and Entra External ID
- Zero code for password reset, MFA, social login; free tiers are generous (Auth0 25,000 MAU; Entra Basic 50,000 MAU). Costs and EU residency, DPA and lock-in need checking before use. For a single-user app they are overkill and add an external dependency to every self-hosted install, conflicting with "self-hostable".

### Logto and Ory
- Worth knowing as alternatives not named in the brief. Logto is MPL-2.0 (conditions: unmodified use is trivial; changed Logto files must be shared). Ory Hydra is a good protocol-only OIDC server if we want to write all UI ourselves, but its licence was not verified in this pass.

## Passwords, passkeys and E2EE key material

- Keep login credentials and encryption keys separate by design. The server must never hold anything that can decrypt a user's content.
- With password-derived keys: the client derives a key-encryption key from a separate passphrase (or from the password using a KDF such as Argon2id with a separate salt and domain separation), never the same value the server verifies. If login uses the same password, the server sees it at login unless a PAKE (for example OPAQUE) is used; so either use a distinct "encryption passphrase" or a PAKE. A password reset on the server then cannot recover content; a recovery key or second device is needed.
- With passkeys: WebAuthn proves identity to the server but gives no key the client can use for content by default. The WebAuthn PRF extension can derive a secret from a passkey, but support varies across platforms and authenticators and was not verified here. Plan for passkeys as a login method only, with a separate wrapped master key (wrapped by passphrase, recovery key, and optionally PRF).
- Consequence for the design now: store users with an opaque `UserId` independent of the IdP subject; keep a table for per-user key-wrapping blobs (empty in v1); do not derive anything encryption-related from the login credential. These are cheap now and avoid rework (design now, build later).
- Desktop clients need a loopback or custom-scheme redirect for OIDC; mobile uses system browser (AppAuth-style); long-lived refresh tokens are stored in OS secure storage (Keychain, Credential Manager, libsecret, Android Keystore). Refresh token rotation with reuse detection is recommended; widgets should use a short-lived access token obtained by the app.

## Licence check

| Candidate | Verdict | Reason |
|---|---|---|
| ASP.NET Core Identity | Pass | MIT, part of ASP.NET Core (not re-verified in this pass) |
| OpenIddict | Pass | Apache-2.0, verified in repo LICENSE |
| Duende IdentityServer | Conditional | Commercial; need a paid or Community Edition licence for production; Community not for redistribution; shipping the IdP to customers needs a redistribution licence |
| Keycloak | Pass | Apache-2.0 |
| Zitadel | Conditional | AGPL-3.0 server; acceptable only as unmodified, separate, network-accessed service (vendor FAQ, not legal advice). Fails if we modify and distribute, or bundle it into a closed-source distributed product, without a commercial licence. SDKs Apache-2.0 |
| authentik | Pass (MIT core) | Do not use enterprise-licensed code without a licence |
| Auth0 / Entra External ID | Pass (as a service) | No code distributed; contractual and data-protection terms apply |
| Logto | Conditional | MPL-2.0 (per vendor page); unmodified separate service is fine; modified Logto source files must be published |
| Ory Hydra/Kratos | Unverified | Check LICENSE before use |

On the AGPL question: AGPL section 13 applies to users interacting with a modified version over a network. Running an unmodified AGPL IdP as a separate process and talking to it through standard OIDC over HTTP does not make our server or clients AGPL, per Zitadel's own FAQ. If we ever redistribute it to customers, we must offer its source and licence text, still separately from our own code. Get legal confirmation before relying on this commercially.

## Open risks and unknowns

- Duende paid prices were not verified (search results conflicted; one snippet mentioned a Standard-tier starter edition at USD 12,000/year, unconfirmed). Community Edition renewal terms are not stated on the page.
- OpenIddict 7.5.0 release date, supported .NET versions and the LICENSE of the latest tag were not independently checked beyond the NuGet listing and repo LICENSE.
- OpenIddict bus factor (one primary maintainer) and our responsibility for security hardening.
- Whether to host a login UI ourselves for native clients (system browser flow) versus embedding web views; the choice affects passkey behaviour on each platform.
- WebAuthn PRF support across Windows, macOS, Linux, Android and iOS was not researched.
- Ory licences, Logto repo licence, and Auth0/Entra EU data residency and current paid pricing were not verified.
- Multi-user and SaaS needs (tenant isolation, SSO for organisations, SCIM) would favour Keycloak or Zitadel later; the walking-skeleton choice should keep the OIDC boundary standard so that a swap is configuration-level.
- Self-hosted customers would need an IdP shipped with the product; this triggers the redistribution questions above for Duende and Zitadel.

## Sources

- [Duende Community Edition](https://duendesoftware.com/products/communityedition)
- [Duende licensing docs](https://docs.duendesoftware.com/general/licensing/)
- [Duende search results incl. pricing page](https://duendesoftware.com/pricing)
- [OpenIddict repository](https://github.com/openiddict/openiddict-core)
- [OpenIddict LICENSE](https://raw.githubusercontent.com/openiddict/openiddict-core/dev/LICENSE.md)
- [OpenIddict on NuGet](https://www.nuget.org/packages/OpenIddict/)
- [ASP.NET Core Identity API for SPAs and tokens](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization)
- [ASP.NET Core passkeys](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/passkeys)
- [Keycloak repository](https://github.com/keycloak/keycloak)
- [Keycloak 26.8.1 release](https://www.keycloak.org/2026/10/keycloak-2681-released)
- [Zitadel licensing FAQ](https://help.zitadel.com/zitadel-licensing-faqs)
- [Zitadel move to AGPL 3.0](https://zitadel.com/blog/apache-to-agpl)
- [authentik repository](https://github.com/goauthentik/authentik)
- [authentik licence discussion #18682](https://github.com/goauthentik/authentik/discussions/18682)
- [authentik pricing](https://goauthentik.io/pricing)
- [Auth0 pricing](https://auth0.com/pricing)
- [Microsoft Entra External ID pricing](https://www.microsoft.com/security/pricing/microsoft-entra-external-id/)
- [Logto self-hosted plans](https://logto.io/self-hosted-plans)
- [Ory Enterprise License](https://www.ory.com/ory-enterprise-license)
