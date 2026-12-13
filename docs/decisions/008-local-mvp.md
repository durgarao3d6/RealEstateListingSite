# ADR 008 · Local demonstration boundary

**Accepted for the local MVP.** This records the implementation at [f6272cc](https://github.com/durgarao3d6/RealEstateListingSite/commit/f6272cc27b4a2475d670294e7b4b4072d9431cd9). The [current PRD](../../prd.md) defines product scope. The [implementation guide](../backend-architecture.md) traces the code.

The immediate business question is whether the team can review an enquiry and understand permitted property interest without external services. The following decisions take precedence over the wider designs for the local release.

| Earlier record | Applied now | Reserved for later |
| --- | --- | --- |
| 001 · Controllers | MVC, direct handlers, separate projects | Additional mapping abstractions where needed |
| 002 · Persistence | Two databases, isolated tracking credentials, five adapter projects, versioned SQL scripts, a Core transaction with a catalogue availability check | Cross-context enlistment, EF migration bundles, delivery and reporting tables |
| 003 · Intake | Individual signals committed directly to tracking SQL with event IDs | Durable batch queue and worker aggregation |
| 004 · Consent | Protected browser grant, optional session reference, revocation and filtered reads | Versioned consent evidence, verified identity links and physical deletion workflow |
| 005 · Retry | Protected 20-minute form scope, unique request key, locked receipt lookup and payload digest | OTP, verified lead resolution, challenge-scoped receipts and outbox |
| 006 · Staff | Development-only local operator with protected cookies, CSRF checks, throttling and fixed expiry | Entra ID, multiple agents and resource policies |
| 007 · Delivery | Manual refresh and manual notes | Notifications, leases, dead letters, summary projections and tracing |

The demo cannot verify a visitor’s identity, send a callback or guarantee delivery of an optional event. The local session cache is process-bound. The identity, retention and scale decisions must be revisited before production. Keep the existing architecture tests and update this matrix, the PRD and the implementation guide together when a capability changes.
