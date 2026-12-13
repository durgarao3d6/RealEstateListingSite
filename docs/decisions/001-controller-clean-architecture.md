# ADR 001 · Controller-based ASP.NET Core and Clean Architecture

> Release note. This record describes the original decision or production target. See [ADR 008](008-local-mvp.md) for the implemented MVP and exceptions.

Accepted for the original scaffold. **[ADR 002](002-module-boundaries.md) supersedes the reference table, shared Infrastructure project and context layout below.** Revisit by a separate decision with migration steps and tests.

## Context and decision

Marketplace reads, consent, lead verification, staff authorization and analytics ingestion have different trust boundaries. Lead qualification must remain testable without HTTP or SQL. Both ASP.NET Core hosts use MVC controllers. Common binding, validation, authorization filters and Problem Details support consistent contracts. Controllers own transport mapping only. We accept a few extra projects and mapping steps to isolate policy changes from storage and UI changes.

Use Clean Architecture inside a modular backend. Group code by business capability within each layer. Keep the catalog and CRM in one deployment until measured scaling or operational needs justify a split. Deploy the event intake API and background worker independently. A classic presentation → business → SQL dependency chain would bind business code to the database. Here the application defines the interface it needs and Infrastructure supplies the adapter at runtime.

## Historical direct project references

| Project | References |
| --- | --- |
| Domain | None |
| Application | Domain |
| Contracts | None |
| Infrastructure | Application |
| Presentation | Application, Contracts |
| Api and Tracking.Api | Presentation, Infrastructure |
| Worker | Infrastructure |

Host references to Infrastructure are for startup registration only. HTTP models stay in Contracts. Shared MVC configuration and mappings go in Presentation. Application inputs and outputs are independent of wire formats. Use one type per file and one use case per application folder. Each project's folder namespace starts with Logili. Keep framework dependencies out of Domain, Contracts and Application. Request an ADR change before widening an edge.

## First feature walkthrough

For property search introduce these files in one reviewed slice after scaffold acceptance.

1. Domain/Catalog defines property rules and price units.
2. Application/Catalog/SearchHomes owns SearchHomesQuery, SearchHomesHandler, HomeSummary and IHomeSearchReader in separate files. Bound page sizes and define stable ordering here.
3. Infrastructure.Catalog implements the reader and owns the SQL Server query, schema and migrations. Propagate cancellation. Keep connection handling out of controllers.
4. Contracts/Catalog/V1 defines public request and response records. Presentation/Catalog maps records to application types.
5. Api/Controllers/V1/PropertiesController binds GET /api/v1/properties, invokes the handler and maps its outcome. Program registers dependencies and starts the server.
6. Test rules without SQL, test HTTP contracts in memory, then exercise the real SQL adapter with an isolated database. Include boundary cases, denied access and stable pagination.
7. apps/web/app contains route composition. apps/web/src/features/catalog owns search components and typed API calls. apps/admin/src/features contains staff features. Keep browser DTOs distinct from domain entities.

## Enforcement and limits

Architecture tests inspect project references and flag common controller and routing violations. They are guardrails, not a complete semantic analyzer. Review all database and authorization changes. Each host has a liveness controller and in-memory HTTP tests. Liveness reports only that the process serves HTTP. Add a separate readiness probe when persistence is introduced. The worker has no jobs until the first queue use case lands.
