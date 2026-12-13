# Logili backend architecture · Local MVP

[Product requirements](../prd.md) · [Run locally](local-demo.md) · [Solution](../backend/Logili.sln) · [Decision record](decisions/008-local-mvp.md) · [Production design](production-design.md)

A buyer visits Krishna Terraces twice, shares the session and submits a callback request. Staff sees **High** and a repeat-view reason. If the tracking service goes offline, the request still saves. The next staff refresh shows **Unknown** until the session can be read again. The separate enquiry remains available because the Core transaction never calls the tracking database.

## 1. What runs today

The buyer uses a server-rendered Next.js site. The operator uses a separate Vite/React app. Two ASP.NET Core MVC APIs serve the local applications. Two SQL Server databases run on one Developer instance. The [start script](../scripts/start.sh) provisions the databases and starts four hosts. The Worker project has no scheduled jobs and does not run in this demo.

```mermaid
flowchart TD
    B["Buyer site · 3000"] -->|Listings and requests| M["Marketplace API · 5100"]
    B -->|Opted-in events| T["Tracking API · 5101"]
    S["Staff portal · 5173"] -->|Staff API| M
    M --> C[(LogiliCore)]
    M -->|Restricted session reads| T
    T --> D[(LogiliTracking)]
```

Use [the runbook](local-demo.md) for a complete installation. Running each API directly with a launch profile is sufficient only for the liveness exercise below. SQL credentials, the bridge key and the operator secret come from the startup scripts.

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

[ADR 001](decisions/001-controller-clean-architecture.md) records the accepted architectural decision. This guide explains how to apply it. See [ADR 008](decisions/008-local-mvp.md) for the choices applied to this release.

## 3. How the projects fit together

The following table is the complete direct reference graph. Adapter names are suffixes of Logili.Infrastructure. The tests enforce these build-time edges. Runtime calls can travel in the opposite direction through application interfaces.

| Project | Direct dependencies |
| --- | --- |
| Domain, Contracts | None |
| Application | Domain |
| Presentation | Application, Contracts |
| Each of Catalog, Crm, Delivery, Reporting, Tracking | Application |
| Api | Application, Contracts, Presentation, Catalog, Crm, Delivery, Reporting |
| Tracking.Api | Application, Contracts, Presentation, Tracking |
| Worker | Application, all five adapters |

The Worker project can reference both sets of adapters at build time. At runtime the [CRM bridge](../backend/src/Logili.Infrastructure.Crm/TrackingBridge.cs) calls [the internal tracking controller](../backend/src/Logili.Tracking.Api/Controllers/InternalController.cs) with a server-side key. A two-second timeout bounds that lookup. Neither public host requires the other database’s connection string.

| Project under backend/src | Owns | Example of misplaced code |
| --- | --- | --- |
| Logili.Domain | Invariants, value objects and policies | A rule that calls SQL or reads HTTP claims |
| Logili.Application | Commands, queries, use cases and interfaces for external work | Returning an MVC result or exposing a database query object |
| Logili.Contracts | Versioned wire requests and responses | Serializing a tracked persistence entity as a public response |
| Logili.Infrastructure.* | SQL Server adapters, EF Core migrations and provider clients | Deciding which customer qualifies for a hot lead |
| Logili.Presentation | Common MVC setup, transport mapping and error conventions | Owning a database transaction |
| Logili.Api | Marketplace and staff controllers, startup wiring | Scoring a lead in a controller |
| Logili.Tracking.Api | Consent-aware event intake and startup wiring | Creating sales contacts from browser identifiers |
| Logili.Worker | Scheduling and invoking background use cases | Reimplementing sales policies for background work |

**The apparent reversal between Application and Infrastructure is deliberate.** At runtime a handler calls an interface such as `IHomeReader`. Application owns that interface. A SQL implementation in Infrastructure references Application to implement it. Startup connects the two through dependency injection. Replacing the SQL reader in a test changes the registration and leaves the handler untouched.

Keep API and worker references to Infrastructure confined to setup. A scoped database context belongs to one unit of work. A long-running worker should create a scope for each batch and release it before waiting. Avoid carrying a database context between requests or sharing one across concurrent tasks.

## 4. Property search

Try this after starting the stack.

```sh
curl 'http://127.0.0.1:5100/api/v1/properties?city=Vijayawada&beds=3&max=8500000&page=0'
```

The seed returns Krishna Terraces and Mango Court in that order. The maximum is inclusive, so Mango Court at exactly ₹85 lakh qualifies. Raising the maximum to ₹90 lakh yields four matches.

1. [PropertiesController](../backend/src/Logili.Api/Controllers/V1/PropertiesController.cs) binds the [request](../backend/src/Logili.Contracts/Catalog/SearchRequest.cs). The filters are `city`, `locality`, `kind`, `beds`, `max` and zero-based `page`. Invalid bounds return 400.
2. [SearchHomesHandler](../backend/src/Logili.Application/Catalog/SearchHomesHandler.cs) converts the whole-rupee budget into [checked integer paise](../backend/src/Logili.Domain/Catalog/InrAmount.cs).
3. [SqlHomeReader](../backend/src/Logili.Infrastructure.Catalog/SqlHomeReader.cs) uses parameterized EF Core SQL. It filters published rows, sorts by paise then ID and reads seven rows at the requested offset. The controller returns up to six homes plus `hasMore`. An empty search returns 200. Detail uses `GET /api/v1/properties/{id}`. Missing and unpublished homes return 404.
4. [Next.js](../apps/web/app/catalog.ts) requests results on the server without caching. The property page preserves the search parameters for the return link.

## 5. Unverified enquiry transaction

```mermaid
sequenceDiagram
    participant B as Buyer
    participant T as Tracking API
    participant A as Marketplace API
    participant C as Core SQL
    B->>A: POST /requests/form
    A-->>B: Protected form scope
    opt Explicit session sharing
        B->>T: POST /events/share
        T-->>B: Opaque reference if available
    end
    B->>A: POST /requests/submit with scope and key
    A->>C: Lock scoped key range
    alt Existing key
        C-->>A: Original receipt or conflict
    else New request
        A->>C: Check listing and commit enquiry
        C-->>A: Receipt ID
    end
    A-->>B: Unverified receipt or error
```

The [form](../apps/web/app/enquiry.tsx) waits at most 900 ms for optional sharing. The [controller](../backend/src/Logili.Api/Controllers/EnquiriesController.cs) validates the contact, permission, nonempty request key and protected 20-minute scope. [SubmitHandler](../backend/src/Logili.Application/Enquiries/SubmitHandler.cs) hashes the submitted command and gives the write a 12-second server deadline.

[EnquiryStore](../backend/src/Logili.Infrastructure.Crm/EnquiryStore.cs) uses a single SQL transaction, a locked range lookup and a unique index on FormScope and RequestKey. Matching retries return the same receipt. Reusing the key with different fields returns 409. Missing or unpublished inventory returns 404 for a new request. The UI keeps a pending payload in memory for retry after a network failure. Reloading the page loses that retry context. There is no contact-based merge, OTP or delivery outbox.

## 6. Consent and session activity

[Browser activity](../apps/web/app/activity.tsx) starts only on acceptance. The preference is in local storage. The [tracking controller](../backend/src/Logili.Tracking.Api/Controllers/ActivityController.cs) issues a protected HTTP-only grant cookie scoped to /events. Calls use POST with the X-Logili header. The [store](../backend/src/Logili.Infrastructure.Tracking/ActivityStore.cs) validates current grants against SQL.

| Endpoint | Behaviour |
| --- | --- |
| /events/allow | Create a 30-day grant. Replace an existing grant on renewed consent. |
| /events/record | Commit one signal. Event IDs suppress retries. Start a new session after 30 minutes of inactivity. |
| /events/share | Return a random reference to the current active session. The Core write stores it without a synchronous lookup. |
| /events/withdraw | Revoke the grant and clear the cookie. Subsequent reads exclude that grant and its sessions. |

The client counts visible, focused time with recent interaction and sends accumulated seconds roughly every ten active seconds or on hide. SQL caps credited seconds against elapsed time since the prior active signal. Page closure may lose the final interval. Last observed activity is not a confirmed departure. A browser identifier cannot establish identity.

The reference is session-scoped. It is not a frozen snapshot or proof of contact ownership. Further activity in the same session can appear on refresh. A shared browser may have several users. Revocation hides the journey on fresh reads and leaves the enquiry intact. A dashboard already open may display old information until refreshed. Expiry and revocation do not physically purge records.

## 7. Staff authentication and priority

The staff app proxies /staff-api to the marketplace. [Session endpoints](../backend/src/Logili.Api/Controllers/StaffSessionController.cs) expose GET /staff-api/session and POST login and logout. [LocalAccess](../backend/src/Logili.Api/Staff/LocalAccess.cs) permits one configured Development operator. The protected cookie and in-memory session expire after 30 minutes without sliding renewal. Restarting the API invalidates staff sessions. Staff writes require an antiforgery token.

| Authenticated route | Purpose |
| --- | --- |
| GET /staff-api/inbox?page=0 | Newest first, 20 requests per page. Load permitted session details separately. |
| GET /staff-api/sessions | Latest 100 consenting sessions. Add the id query parameter for up to 500 events in sequence order. |
| PUT /staff-api/inbox/{id} | Save New, Reviewing or Closed and the current internal note, up to 1,000 characters. |

[DeskHandler](../backend/src/Logili.Application/Staff/DeskHandler.cs) filters shared events to the requested home. [Interest.Assess](../backend/src/Logili.Domain/Enquiries/Interest.cs) returns High at two views or 120 active seconds. Other shared journeys are Standard. Unavailable journeys are Unknown. This is computed at read time. The inbox works during tracking outages, while the sessions endpoint returns 503. No staff assignments, multi-agent history or automatic notifications run.

## 8. Persistence, verification and limits

[database.sh](../scripts/database.sh) applies numbered SQL scripts before starting the APIs. The [catalogue](../database/catalog/001-homes.sql), [CRM](../database/crm/001-enquiries.sql) and [tracking](../database/tracking/001-activity.sql) scripts are authoritative. The deployment checks database isolation. Catalogue and CRM share a database and Core can query both schemas. Adapter project references alone do not enforce per-table restrictions. Reporting and Delivery projects are reserved.

The [verified run](https://github.com/durgarao3d6/RealEstateListingSite/actions/runs/49125660642) passed 15 .NET tests across architecture, HTTP/access and business rules. The separate [acceptance job](../scripts/acceptance.sh) checks SQL isolation, paging, concurrent submission, tracking and restart persistence. The [browser script](../scripts/demo.py) exercises both buyer choices and operator follow-up.

No high-volume load certification, automated deletion, real messaging or production identity is included. The [production design](production-design.md) covers future verification, retries, delivery, reporting and scale assumptions.

## 9. How to deliver a change

Start with one user-visible outcome and one failure case. Add the smallest complete path through the relevant projects. A new requirement to change lead scoring belongs in a policy and tests. A change to CRM JSON belongs in Contracts and mapping. A slow query belongs in the adapter and its performance evidence.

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
