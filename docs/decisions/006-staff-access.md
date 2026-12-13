# ADR 006 · Staff identity and request protection

> Release note. This record describes the original decision or production target. See [ADR 008](008-local-mvp.md) for the implemented MVP and exceptions.

**Accepted design, pending integration.** Use single-tenant Microsoft Entra ID through OpenID Connect authorization code flow with PKCE. Host the staff SPA and its backend under one origin. The server completes the exchange. Keep tokens server-side and issue a short-lived Secure HttpOnly session cookie. Validate issuer, tenant, audience, state and nonce. Share protected key material across replicas. Require antiforgery tokens on cookie-authenticated writes. Apply MFA through tenant policy. Never ship a production password bypass.

Use a fallback authenticated policy on staff routes, named capability policies and resource checks. Anonymous access is explicit for public operations. Restrict staff roles through approved app role assignments. Resolve team membership from trusted server data. No UI control, URL parameter or browser token conveys staff privileges.

| Role | Scope |
| --- | --- |
| Sales agent | Assigned leads, permitted notes and follow-ups only |
| Manager | Team pipeline, assignment and reporting |
| Marketing | Approved aggregate summaries only |
| Administrator | Configuration and account operations. Lead access requires its own permission. |
| Worker | Restricted service identity per job, with no interactive login |

Pass an explicit, required actor scope into every query and command, including exports and raw SQL. Include ownership in the update predicate and handle concurrent reassignment. Use resource authorization for detail and mutation checks. Avoid relying on EF global filters for authorization. Recheck at execution time for asynchronous exports. Audit sensitive operations without copying customer content. Test a changed lead ID, direct export, stale team assignment and revoked role.

## Public endpoints

Use ASP.NET Core rate limiting for local load shedding and a shared atomic quota store for limits across replicas. Apply trusted proxy configuration before deriving source IP. Default to same origin. Allow only named origins where cross-origin access is necessary. CORS cannot authenticate arbitrary clients.

- Require a server-validated CAPTCHA before sending an OTP. Reserve per-contact, per-source and global provider budget before dispatch. Start with a 60-second resend delay, five sends per hour per normalized contact and five attempts per challenge. Use keyed contact hashes for quota keys. Stop sending if quota state is unavailable. Respond uniformly to avoid account disclosure. Reconcile ambiguous delivery before resending.
- Check signed tracking grants, batch shape, event rate and plausible intervals. Limit repeated contributions per property and time window. Accept appointments and verified conversions only from authoritative server records. Treat client signals as advisory.
- Keep demo codes and simulated delivery isolated from production configuration. Test quota enforcement with multiple replicas and a disabled provider.

These limits are starting choices for controlled testing. Validate accessibility, provider spend limits and false positives before pilot.
