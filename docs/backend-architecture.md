# Logili backend architecture | A guide for the team

**Baseline** • [Controller scaffold a1f2692](https://github.com/durgarao3d6/RealEstateListingSite/tree/a1f2692b338dad9d45eaa882d22ac133b6f526b0) · .NET 10 · [Open the solution](../backend/Logili.sln)

Imagine a buyer in Vijayawada who compares three flats, declines analytics and requests a callback. At that moment the analytics pipeline is down. **Can the buyer still reach an agent?** Our design requires the answer to be yes. The callback needs a verified contact, a durable record and an owner. It has no dependency on a page-view event, a score or a running analytics worker.

That example explains much of Logili's architecture. We separate work by what must succeed together, who is allowed to see it and how quickly the result must be available.

[Current implementation](#1-what-runs-today) · [Decisions](#2-why-this-shape) · [Dependencies](#3-how-the-projects-fit-together) · [Search](#4-first-feature-a-property-search) · [Lead intake](#5-a-verified-enquiry-from-start-to-finish) · [Analytics](#6-what-the-tracking-system-can-know) · [Operations](#8-failure-and-recovery) · [Contributing](#10-how-to-deliver-a-change)

## 1. What runs today

The repository has three executable projects, five class libraries and three test projects. The two APIs serve liveness checks. The worker starts and waits. The core libraries reserve boundaries for business features. **There is no working property search, SQL database, authentication, tracking or lead processing yet.** The examples in sections 4–9 are proposed designs for implementing the [PRD](../prd.md) and [delivery plan](../PLAN.md).

Run from the repository root with the .NET 10 SDK.

```sh
dotnet build backend/Logili.sln -c Release
dotnet test backend/Logili.sln -c Release --no-build
```

Start each API in its own terminal with the checked-in HTTP launch profile.

```sh
dotnet run --project backend/src/Logili.Api --launch-profile http
dotnet run --project backend/src/Logili.Tracking.Api --launch-profile http
```

| Check | Expected HTTP 200 payload |
| --- | --- |
| [GET localhost:5100/health](http://localhost:5100/health) | `{"service":"Logili.Api","status":"alive"}` |
| [GET localhost:5101/health](http://localhost:5101/health) | `{"service":"Logili.Tracking.Api","status":"alive"}` |

### Trace the first request in your debugger

1. Open [the marketplace entry point](../backend/src/Logili.Api/Program.cs). It creates the host and calls two shared configuration methods. This is the composition root, the place that selects concrete implementations at startup.
2. Read [HttpConfiguration](../backend/src/Logili.Presentation/Configuration/HttpConfiguration.cs). It registers MVC and Problem Details, then configures exception handling, status code pages and controller routing.
3. Set a breakpoint in [HealthController.Get](../backend/src/Logili.Api/Controllers/HealthController.cs). MVC selects this action for the route. The action returns a [typed response](../backend/src/Logili.Contracts/Operations/LivenessResponse.cs). A process check has no domain decision, so it needs no handler or database.
4. Try an unknown path. Expect a 404 with a Problem Details body. [HostTests](../backend/tests/Logili.IntegrationTests/HostTests.cs) exercises both hosts in memory. The [tracking controller](../backend/src/Logili.Tracking.Api/Controllers/HealthController.cs) identifies a different process.

Start the [worker](../backend/src/Logili.Worker/Program.cs) with `dotnet run --project backend/src/Logili.Worker`. It has no HTTP listener or jobs. Later, give each process a readiness check for the dependencies it actually needs. Losing analytics should never mark the marketplace unavailable.

## 2. Why this shape

Three choices answer three different questions.

| Question | Choice | Consequence |
| --- | --- | --- |
| How does HTTP enter the system? | ASP.NET Core MVC controllers | Routes, binding, validation and response types have a discoverable home. Both APIs share conventions. |
| Which code may depend on which other code? | Clean Architecture | Application defines what it needs from storage. Infrastructure implements it. Business rules can run in a test without a server. |
| Which capabilities run together? | Modular marketplace with separate tracking intake and worker | Catalogue and CRM can share a transaction where justified. Bursty tracking and delayed work can scale independently. |

A controller is the HTTP adapter. A use case coordinates a user goal. A domain object protects a business rule. A persistence adapter translates the goal into database work. Separating these responsibilities costs some mapping code. It pays off when an agent dashboard, a background import and a public endpoint all need to obey the same rule.

Keep catalogue, enquiries and sales operations in the marketplace process initially. Extracting each as a network service today would turn a simple enquiry into a distributed consistency problem. Separate processes also share resources until we isolate them. A tracking workload can still saturate a shared SQL server, so connection budgets and load tests matter.

[ADR 001](decisions/001-controller-clean-architecture.md) records the accepted architectural decision. This guide explains how to apply it. The proposed storage, retry and API details below remain open to review.

## 3. How the projects fit together

Each arrow means **the project at the tail directly references the project at the head**. This is a build-time diagram. A request takes a different path at runtime.

```mermaid
flowchart TD
    A[Logili.Api] --> P[Logili.Presentation]
    T[Logili.Tracking.Api] --> P
    A --> I[Logili.Infrastructure]
    T --> I
    W[Logili.Worker] --> I
    P --> C[Logili.Contracts]
    P --> U[Logili.Application]
    I --> U
    U --> D[Logili.Domain]
```

| Project under backend/src | Owns | Example of misplaced code |
| --- | --- | --- |
| Logili.Domain | Invariants, value objects and policies | A rule that calls SQL or reads HTTP claims |
| Logili.Application | Commands, queries, use cases and interfaces for external work | Returning an MVC result or exposing a database query object |
| Logili.Contracts | Versioned wire requests and responses | Serializing a tracked persistence entity as a public response |
| Logili.Infrastructure | SQL Server adapters, EF Core migrations and provider clients | Deciding which customer qualifies for a hot lead |
| Logili.Presentation | Common MVC setup, transport mapping and error conventions | Owning a database transaction |
| Logili.Api | Marketplace and staff controllers, startup wiring | Scoring a lead in a controller |
| Logili.Tracking.Api | Consent-aware event intake and startup wiring | Creating sales contacts from browser identifiers |
| Logili.Worker | Scheduling and invoking background use cases | Reimplementing sales policies for background work |

**The apparent reversal between Application and Infrastructure is deliberate.** At runtime a handler calls an interface such as `IHomeSearchReader`. Application owns that interface. A SQL implementation in Infrastructure references Application to implement it. Startup connects the two through dependency injection. Replacing the SQL reader in a test changes the registration and leaves the handler untouched.

Keep API and worker references to Infrastructure confined to setup. A scoped database context belongs to one unit of work. A long-running worker should create a scope for each batch and release it before waiting. Avoid carrying a database context between requests or sharing one across concurrent tasks.

## 4. First feature, a property search

Suppose the buyer asks for three-bedroom apartments below ₹90 lakh in Vijayawada. A proposed request is `GET /api/v1/properties?cityId=2&beds=3&maxPriceInr=9000000&limit=20`. The city ID is illustrative.

```mermaid
sequenceDiagram
    participant UI as Public site
    participant API as PropertiesController
    participant App as SearchHomesHandler
    participant SQL as SQL reader
    UI->>API: Filters and page cursor
    API->>App: Typed query and cancellation token
    App->>SQL: Read published homes within bounds
    SQL-->>App: Projected rows and next cursor
    App-->>API: Search outcome
    API-->>UI: Versioned response
```

| Proposed file or folder | Responsibility |
| --- | --- |
| Logili.Contracts/Catalog/V1/SearchHomesRequest.cs | Define filter names, units and optional fields. Keep each response type separate. |
| Logili.Api/Controllers/V1/PropertiesController.cs | Bind inputs, pass cancellation, call the handler and select the response. |
| Logili.Presentation/Catalog/SearchHomesMapping.cs | Convert wire models to application inputs and public outputs. |
| Logili.Application/Catalog/SearchHomes/ | Put SearchHomesQuery, SearchHomesHandler, HomeSummary and IHomeSearchReader in separate files. Bound the result size and choose a stable sort. |
| Logili.Domain/Catalog/ | Define reusable property and price rules. A read-only projection need not instantiate every domain entity. |
| Logili.Infrastructure/Catalog/SqlHomeSearchReader.cs | Filter published homes in SQL, project the fields needed by the listing card and pass cancellation to the database. |

Store monetary values with explicit units and decimal precision. A rent per month and a sale price have different meanings. Format lakhs and crores at the UI boundary. For price sorting, order by price and then unique property ID. Include both values in the continuation cursor and validate it against the filters. Test two homes at the same price on opposite sides of a page boundary.

Return a successful empty list for a valid search with no matches. Return a validation problem for contradictory price bounds. Keep private owner details out of the projection. Cache only public results and invalidate affected entries when listings are withdrawn. Recheck availability when accepting an enquiry.

## 5. A verified enquiry from start to finish

The buyer requests a callback, loses connectivity after submitting and presses Submit again. A second buyer later uses the same family laptop. These are different problems and require different identifiers.

| Identifier | What it establishes | What it cannot establish |
| --- | --- | --- |
| Browser ID | Continuity of an opted-in browser | Which family member is browsing |
| Session ID | A period of activity under an agreed timeout | Exact departure time |
| Challenge ID | Which contact verification attempt is being completed | Permission to associate browsing history |
| Idempotency key | A retry of one submission within a defined scope | Whether two different enquiries belong to the same person |
| Lead ID | The CRM record used by sales | That all activity on a device belongs to this lead |
| Enquiry ID | A distinct request about a property | Permission for future promotional contact |

### Proposed transaction boundary

```mermaid
sequenceDiagram
    participant Buyer
    participant API as Marketplace API
    participant DB as SQL Server
    participant Worker
    Buyer->>API: Submit challenge proof and request key
    API->>DB: Check prior result within caller scope
    alt Matching retry
        DB-->>API: Previously committed receipt
    else New request
        API->>DB: Verify and consume proof, record enquiry and owner
        API->>DB: Save receipt and pending notification in same transaction
        DB-->>API: Commit confirmed
    end
    API-->>Buyer: Enquiry receipt
    Worker->>DB: Claim pending notification
    Worker->>Worker: Simulate agent alert in demo
    Worker->>DB: Record delivery outcome
```

1. Issue a short-lived challenge for the supplied contact and purpose. Limit attempts. A local simulated code demonstrates the flow only. Production requires a real delivery provider and server-side verification.
2. Bind the request key to a caller scope and a fingerprint of the request fields. On a matching retry return the original receipt even if the challenge has since been consumed. Reject key reuse with different input. Never expose a receipt based on a guessable key alone.
3. Within the transaction, recheck listing availability, consume a valid proof once, resolve the verified contact, create or reuse the lead and append the enquiry. Enforce uniqueness in SQL to handle concurrent requests. If verified identifiers conflict, send the case for review. Do not silently combine two customers.
4. Assign an eligible agent or put the enquiry into a visible unassigned queue. Record the assignment and a pending alert in the same commit. A pending alert saved alongside a business change is called a **transactional outbox** record.
5. Acknowledge success only after commit. The worker handles alerts outside the transaction. A provider timeout may leave delivery uncertain. Reuse a delivery identifier when supported and reconcile ambiguous outcomes before resending.

A repeat enquiry for a different flat deserves its own history entry. It may belong to the same lead. A network retry of the first enquiry deserves the same receipt. Test both cases separately.

## 6. What the tracking system can know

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

## 7. Data ownership and staff access

Start with logical ownership in SQL Server. The following are candidate boundaries, not existing tables or a requirement to create separate databases.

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

## 8. Failure and recovery

| Incident | Expected behaviour | Evidence to inspect |
| --- | --- | --- |
| Tracking unavailable | Search and verified enquiries continue. Cap client retries. | Intake error rate and successful enquiry probes |
| SQL commit outcome unknown | Retry with the same scoped request key. Resolve the receipt before creating another record. | Receipt, enquiry and outbox IDs |
| Worker crashes after claiming work | Expire the claim, retry safely and surface exhausted attempts for review. | Oldest pending age, attempts and delivery receipts |
| Two managers assign the same lead | Use a concurrency token. Reject stale edits and show the current owner. | Assignment history and conflict count |
| Consent withdrawn while events wait | Recheck permission before processing. Suppress revoked associations. | Consent revision and suppressed event count |
| Search becomes slow | Inspect the actual query plan and busiest filters before adding indexes or caches. | Latency percentiles, logical reads, locks and pool waits |

Correlate requests, jobs and retries with opaque identifiers. Keep credentials, contact details and verification codes out of logs. Give support staff a way to answer “Was this enquiry saved?” independently of “Was an alert delivered?”

## 9. Capacity planning

The plan models one million sessions per day at 30 events each. That gives 30 million events per day, about 347 per second on average. The proposed peak of 5,000 events per second is about 14 times the average. **These are workload assumptions. No capacity has been demonstrated.**

A ten-minute processing outage at that peak would accumulate three million events if intake kept accepting them. At 7,000 events processed per second with 5,000 still arriving, clearing the backlog would take roughly 25 minutes. This is why a worker benchmark must include recovery under continuing traffic.

1. Establish a baseline with realistic listing distribution, repeated filters and simultaneous enquiries. Track p95 search below 400 ms and durable event acceptance below 100 ms as initial targets. Record throughput, errors and hardware with the results.
2. Run the same test while pausing workers. Check that enquiry latency and success remain acceptable. Restart consumers and measure backlog recovery and duplicate handling.
3. If SQL contention is the bottleneck, isolate connection pools, bound concurrency and examine indexes. Consider dedicated telemetry storage or a broker when measurements support it. Cache public data only after defining invalidation.
4. Before adding API replicas, remove process-local correctness assumptions. Share required authentication keys, coordinate rate limits and keep durable state outside the host. Run versioned migrations once per deployment and rehearse backup restoration.

## 10. How to deliver a change

Start with one user-visible outcome and one failure case. Add the smallest complete path through the relevant projects. A new requirement to change lead scoring belongs in a policy and tests. A change to CRM JSON belongs in Contracts and mapping. A slow query belongs in the adapter and its performance evidence.

| Test project | Present coverage | Extend with |
| --- | --- | --- |
| [ArchitectureTests](../backend/tests/Logili.ArchitectureTests/DependencyTests.cs) | Direct project edges, core reference restrictions and source checks for common controller violations | Checks for new boundaries and prohibited dependencies |
| [IntegrationTests](../backend/tests/Logili.IntegrationTests/HostTests.cs) | Both hosts, liveness payloads and missing routes | Real SQL Server migrations, concurrent retries, access isolation and restart behaviour |
| UnitTests | Empty at this checkpoint | Pure domain rules, timeouts, scoring and use cases with substitute adapters |

The architecture checks scan project XML and selected source patterns. They cannot prove that every authorization rule or query is correct. Review the actual code paths. [CI](../.github/workflows/verify.yml) builds the solution, runs backend tests and checks both frontends.

### Pull request checklist

- [ ] Identify the PRD outcome, authoritative data owner and failure behaviour.
- [ ] Keep startup, transport, use case, domain policy and persistence in their respective projects.
- [ ] Document API compatibility, input bounds, cancellation and error responses.
- [ ] For writes, describe the transaction, retry behaviour and concurrent-request test.
- [ ] For personal data, test denied access, opt-out and withdrawal. Check logs and exports.
- [ ] Include migration and recovery steps when storage changes.
- [ ] Link test evidence. Update this guide as planned behaviour becomes executable. Record changes to the dependency graph in a new architecture decision.

For the first review, ask one engineer to trace the successful request and another to explain what happens if the process stops just after commit. If both can point to the record that proves the outcome, the design is ready for a meaningful failure test.
