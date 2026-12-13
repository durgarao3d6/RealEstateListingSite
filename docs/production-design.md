# Logili · Production design and open gates

**Future design.** These scenarios preserve the wider engineering plan. They are not acceptance claims for the [running MVP](backend-architecture.md). [ADR 008](decisions/008-local-mvp.md) identifies the differences. The [original PRD](archive/original-prd.md) records stakeholder goals. Reconfirm requirements and budget before implementation.

| Team decision | Read when working on |
| --- | --- |
| [002 · Modules and databases](decisions/002-module-boundaries.md) | References, grants, EF contexts and migration deployment |
| [003 · Durable intake](decisions/003-tracking-intake.md) | SQL batching, event volume and acknowledgement |
| [004 · Consent](decisions/004-consent.md) | Anonymous visitors, association, withdrawal and replay |
| [005 · Verified writes](decisions/005-enquiry-retries.md) | OTP budgets, transaction retries and disconnects |
| [006 · Staff access](decisions/006-staff-access.md) | Entra ID, agent scope, quotas and public endpoints |
| [007 · Delivery](decisions/007-delivery.md) | Leases, scoring, reporting and tracing |

## Proposed handler and result conventions

Inject one concrete application handler per use case directly through DI. Avoid a mediator dependency. Use an application-owned Result<T> for expected validation, conflict, forbidden and missing-resource outcomes. Presentation maps these to 400, 409, 403 and 404 with Problem Details. Authentication challenges return 401. Exceptions represent unexpected faults. Log them once and return sanitized errors. Propagate cancellation on reads. Use bounded server deadlines on accepted writes under ADR 005.

Start with indexed SQL for structured filters. Review a dedicated search projection if typo tolerance, relevance ranking or geographic search becomes required and SQL cannot satisfy acceptance examples, or if representative peak tests still miss 400 ms p95 after query and index tuning. Compare relevance, latency, indexing delay and operational cost before selecting an engine. SQL remains authoritative for availability.

## A verified enquiry from start to finish

The buyer requests a callback, loses connectivity after submitting and presses Submit again. A second buyer later uses the same family laptop. These are different problems and require different identifiers.

| Identifier | What it establishes | What it cannot establish |
| --- | --- | --- |
| Browser ID | Continuity of an opted-in browser | Which family member is browsing |
| Session ID | A period of activity under an agreed timeout | Exact departure time |
| Challenge ID | Which contact verification attempt is being completed | Permission to associate browsing history |
| Idempotency key | A retry of one submission within a defined scope | Whether two different enquiries belong to the same person |
| Lead ID | The CRM record used by sales | That all activity on a device belongs to this lead |
| Enquiry ID | A distinct request about a property | Permission for future promotional contact |

### Transaction boundary

The anonymous caller scope is the verified challenge ID, including when the buyer declines analytics. A protected retry credential authenticates the caller. A public ID alone is insufficient. [ADR 005](decisions/005-enquiry-retries.md) defines the retry and timeout rules.

```mermaid
sequenceDiagram
    participant B as Buyer
    participant A as Marketplace API
    participant D as Core SQL
    participant W as Delivery worker
    B->>A: Verify one-time code
    A->>D: Commit attempt separately and issue proof on success
    B->>A: Submit proof and request key
    A->>D: Insert unique in-progress receipt in transaction
    alt Claim acquired
        A->>D: Check listing, consume proof and append enquiry
        A->>D: Save assignment, outbox and completed receipt
        D-->>A: Commit confirmed
    else Duplicate key
        A->>D: Roll back and reread committed receipt on primary
        D-->>A: Match scope and request fingerprint
    end
    A-->>B: Original receipt or conflict
    W->>D: Lease committed outbox message
    W->>D: Record outcome with current lease token
```

Verification attempts survive a later rollback. Receipt, proof consumption, availability check and alert intent share one Core transaction across contexts. Analytics consent and score retrieval remain outside it. Retry the complete unit through the EF execution strategy and reconcile an unknown commit from the primary. No external calls belong in that retry delegate.

A repeat enquiry for a different flat deserves its own history entry. It may belong to the same lead. A network retry of the first enquiry deserves the same receipt. Test both cases separately.

## What the tracking system can know

Treat the browser as an untrusted source of engagement signals. The marketplace owns verified conversions. A client event named “visit booked” cannot create an appointment or grant sales access.

```mermaid
flowchart TD
    V[Visitor] --> Q{Analytics allowed?}
    Q -->|Yes| T[Tracking API]
    Q -->|No| B[Browse without optional tracking]
    T --> E[Durable event intake]
    E --> W[Worker]
    W --> R[Engagement summaries]
    V --> F[Verified enquiry]
    F --> L[CRM lead]
    R --> G{Association permitted?}
    G -->|Yes| L
```

- **Consent.** Optional collection starts off. Check permission at intake and before linking or replaying an event. Declining must leave search and enquiries usable. Keep analytics, history association and promotional outreach separate.
- **Time.** Record page identity, session, event ID, observed time and server receipt time. Count bounded intervals only while the page is visible and the user is active. Merge overlapping intervals across tabs. Use last observed activity when a browser disappears. Never present that estimate as an exact exit time.
- **Data minimisation.** Allowlist event names and structured fields. Prefer property and locality IDs to raw URLs. Keep form text, OTPs, phone numbers and email addresses out of telemetry. A searched city expresses interest and says nothing certain about physical location.
- **Delivery.** Acknowledge accepted events after durable intake. Consumers must tolerate duplicates and late arrivals. Track processing lag. An event ID prevents counting a transport retry twice. Separate scoring caps limit repeated actions with different IDs.
- **Withdrawal.** Stop collection, invalidate the association and prevent queued events from rebuilding it. Process access, deletion and unsubscribe requests through verified workflows. Define retention separately for raw events, contact records, audit trails and backups before launch.

### Explaining an interest score

“Returned on two days, viewed the same apartment three times and requested a site visit” gives an agent useful context. Store the rule version, contributing facts, calculation time and reason with each score. Set caps and decay windows. A verified site visit can contribute even when analytics was declined. Missing tracking data is unknown interest. Ranking a customer should never grant contact permission.

## Data ownership and staff access

Two SQL databases are required from initial persistence. Adapter projects and context types are separate today. The following business responsibilities span those physical owners as specified by ADR 002. A schema alone cannot prevent a raw SQL query.

| Owner | Authoritative records | Key constraint |
| --- | --- | --- |
| Catalogue | Listings, localities, publication status, media metadata | Public reads expose published inventory only |
| Consent and identity | Permissions, verification challenges, permitted associations | A browser token grants no account access |
| Tracking | Sessions and append-only engagement events | Unique event IDs and bounded retention |
| CRM | Leads, enquiries, assignments, notes, visits and follow-ups | Keep changes attributable and preserve enquiry history |
| Reporting | Derived summaries and attribution | Show aggregation window and last refresh time |
| Delivery | Pending alerts, attempts and outcomes | Deduplicate work and expose permanent failures |

Apply access rules on the server to lists, detail views, exports and background jobs. Derive the actor from authenticated credentials. An agent sees assigned leads only. A manager sees the authorized team. Marketing receives aggregates. Administrative permissions should be explicit. An agent changing a URL to another lead's ID must not gain access to its notes or linked timeline.

Use UTC for persisted instants. Keep the team's business timezone and working calendar for follow-up deadlines. Define “first contact” as an explicit logged action before measuring response time. For a conversion rate, use the same cohort and date window in numerator and denominator. Show total verified enquiries separately from conversions attributed to consenting browsers.

## Failure and recovery

| Incident | Expected behaviour | Evidence to inspect |
| --- | --- | --- |
| Tracking unavailable | Search and verified enquiries continue. Cap client retries. | Intake error rate and successful enquiry probes |
| SQL commit outcome unknown | Retry with the same scoped request key. Resolve the receipt before creating another record. | Receipt, enquiry and outbox IDs |
| Worker crashes after claiming work | Expire the claim, retry safely and surface exhausted attempts for review. | Oldest pending age, attempts and delivery receipts |
| Two managers assign the same lead | Use a concurrency token. Reject stale edits and show the current owner. | Assignment history and conflict count |
| Consent withdrawn while events wait | Recheck permission before processing. Suppress revoked associations. | Consent revision and suppressed event count |
| Search becomes slow | Inspect the actual query plan and busiest filters before adding indexes or caches. | Latency percentiles, logical reads, locks and pool waits |

Correlate requests, jobs and retries with opaque identifiers. Keep credentials, contact details and verification codes out of logs. Give support staff a way to answer “Was this enquiry saved?” independently of “Was an alert delivered?”

## Capacity planning

The plan models one million sessions per day at 30 events each. That gives 30 million events per day, about 347 per second on average. The proposed peak of 5,000 events per second is about 14 times the average. **These are workload assumptions. No capacity has been demonstrated.**

A ten-minute processing outage with the full 5,000 events/s peak sustained for all ten minutes would accumulate three million events if intake kept accepting them. At 7,000 events processed per second with 5,000 still arriving, clearing the backlog would take roughly 25 minutes. This is why a worker benchmark must include recovery under continuing traffic.

1. Establish a baseline with realistic listing distribution, repeated filters and simultaneous enquiries. Track p95 search below 400 ms and durable event acceptance below 100 ms as initial targets. Record throughput, errors and hardware with the results.
2. Run the same test while pausing workers. Check that enquiry latency and success remain acceptable. Restart consumers and measure backlog recovery and duplicate handling.
3. If SQL contention is the bottleneck, isolate connection pools, bound concurrency and examine indexes. Move Tracking to dedicated compute if a shared instance becomes saturated. Consider a broker under ADR 003. Cache public data only after defining invalidation.
4. Before adding API replicas, remove process-local correctness assumptions. Share required authentication keys, coordinate rate limits and keep durable state outside the host. Run versioned migration bundles in a deployment job, never at startup, and rehearse backup restoration.
