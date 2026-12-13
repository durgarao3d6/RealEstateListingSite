# ADR 002 · Module ownership and database boundaries

> Release note. This record describes the original decision or production target. See [ADR 008](008-local-mvp.md) for the implemented MVP and exceptions.

**Accepted for implementation.** Supersedes the direct references in [ADR 001](001-controller-clean-architecture.md). Retains controller-based MVC and inward dependencies.

## What the build enforces

Each row is a separate assembly named Logili.Infrastructure plus the suffix. Each owns an internal EF Core context with a default schema. No adapter assembly may reference a sibling. The database assignments below are deployment decisions. The scaffold has no connections, registered contexts or tables.

| Suffix | Context | Database and schema | Sole writer for |
| --- | --- | --- | --- |
| Catalog | CatalogDbContext | LogiliCore.catalog | Listings and publication status |
| Crm | CrmDbContext | LogiliCore.crm | Contact challenges, proofs, contact permissions, receipts, leads, assignments and score inbox |
| Delivery | DeliveryDbContext | LogiliCore.delivery | Core outbox, leases and delivery attempts |
| Reporting | ReportingDbContext | LogiliCore.reporting | Summary projections and refresh checkpoints |
| Tracking | TrackingDbContext | LogiliTracking.tracking | Optional consent ledger, activity, aggregation and engagement outbox |

The catalogue exposes a narrowly scoped availability check. CRM owns contact verification. Tracking consent is a different decision, and it never participates in the enquiry commit. The tracking host has no Core connection string. The marketplace has no Tracking connection string. The worker is the explicit bridge and should use separate, narrowly granted credentials per operation. Two databases on one SQL instance still share CPU, memory and storage. Isolate instances when resource contention warrants it.

## Direct project edges

| From | May reference |
| --- | --- |
| Domain and Contracts | Nothing |
| Application | Domain |
| Presentation | Application, Contracts |
| Each Infrastructure module | Application |
| Api | Presentation, Contracts, Application, Catalog, Crm, Delivery and Reporting adapters |
| Tracking.Api | Presentation, Contracts, Application and Tracking adapter |
| Worker | Application and all five adapters |

Transitive project references are disabled. [Architecture tests](../../backend/tests/Logili.ArchitectureTests/DependencyTests.cs) check the declared graph and walk Tracking.Api's dependencies. Shared Domain, Application and Contracts remain logical capability folders. They provide no compile-time isolation between their own namespaces. Keep public ports narrow, keep database types internal, and review DI registrations with each new adapter. Project boundaries cannot restrict arbitrary SQL. Before a pilot, test grants with the deployed identities, including denial of all Core access from tracking. The Core enquiry credential needs only the named catalogue check, CRM operations and outbox append. Keep administration and migration privileges separate.

## A transaction across contexts

Application defines an enquiry unit-of-work port with operations expressed in business terms. The marketplace composition root wires the adapters. Each adapter creates its own context against the same open Core connection for this command. An Infrastructure coordinator in Crm owns the transaction and calls application-defined participant interfaces. At registration, the host supplies scoped connection and transaction access to each participant. Keep SQL handles out of Application. Each participating context enlists via `UseTransactionAsync` before its first operation. Execute sequentially, validate availability under a lock held through commit, write CRM and delivery changes and commit once. Follow [ADR 005](005-enquiry-retries.md) on replay. No distributed transaction or synchronous tracking dependency.

Each context owns migrations and a schema-specific history table. Build reviewed migration bundles per context, apply them once in a deployment job with migration credentials and check readiness before traffic. Never migrate on API or worker startup. Expand the schema first and retire old columns only after previous readers have drained. Test rollback and restore on a disposable SQL Server.

**Trade-off.** More projects and explicit enlistment buy isolation of adapters. A shared context would make cross-module queries too easy. Per-module servers for every Core capability would make the first enquiry unnecessarily distributed.

[EF Core cross-context transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions#cross-context-transaction)
