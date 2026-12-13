# Logili delivery plan

**First release** — Follow the [MVP scope](docs/mvp-scope.md) for the local demonstration. Capture unverified enquiries without OTP or paid integrations. Verified leads, external messaging and production identity are later milestones.

The local MVP is implemented. See the [runbook](docs/local-demo.md). The wider product plan follows. See the [updated architecture and ADRs](docs/backend-architecture.md) and [business requirements](prd.md). Items below describe planned work.

1. Establish README, contributor guardrails and this plan.
2. Build the SQL Server catalogue, migrations, repeatable seed, .NET API and staff authentication. Verify restart and denied access.
3. Add separate event intake and workers, anonymous sessions, consent, scoring and transactional enquiries. Exercise replay and opt-out.
4. Build Concept B search, regional landing pages, listing detail, comparison and enquiry. Verify browser navigation on phones and desktop.
5. Build staff CRM, timeline, assignment, appointments, listing management and reporting. Verify the journey from anonymous search through follow-up.
6. Wire Compose, CI, tests and operator documentation. Rehearse from a clean volume.
7. Production gate. Measure search p95 below 400 ms and ingestion p95 below 100 ms under a documented load profile. Model 1M sessions/day, 30 events/session and 5k peak events/s. Measure queue lag, SQL locks, error rates and backup restoration. Scale workers and partition telemetry before splitting business services. Require privacy, accessibility and operational reviews before live traffic.

Use fictional data and simulated outreach throughout. Keep city-specific themes independent of navigation. Record delivered scope and deferred work in README.

## Post-MVP PRD revision · verified leads

Lead creation requires a single-use contact challenge even when optional tracking is declined. In local demos expose the code only through an explicitly labelled simulation. Before launch replace it with an external delivery provider and disable demo mode. Match by normalized verified contact, preserve each enquiry, never merge on shared browser alone. Include only opted-in journeys. Route by round robin with manager override. Sales sees assigned leads, managers see team, marketing gets aggregates and admins manage settings.

Prioritize the seven PRD acceptance flows. Test opt-in activity, challenge and replay rejection, merged profiles and scores, assigned-agent alerts, manager reporting, decline with zero personal analytics, and access/deletion requests. Use a configurable hot threshold and document follow-up SLA, retention, stale lead handling and unsubscribe. Prefer inline offers over forced exit prompts. Distinguish last observed activity from actual departure. No checkout, reservation, live messaging, mobile client or AI in v1.

Before pilot verify real OTP delivery, working-hours escalation, notification delivery and retries, account lifecycle, consent wording, retention and deletion with legal review. Measure conversion on linked consenting browsers separately from total verified enquiries. Require sales acceptance and train staff. Review lead quality and rules monthly.

## Solution boundaries

The scaffold checkpoint replaces the early single-project prototype. Start with SDK projects and empty React shells. Land features incrementally only after all three builds succeed.

| Project | Responsibility |
| --- | --- |
| Logili.Domain | Business policies and invariants, no framework dependencies |
| Logili.Contracts | Versionable request and response records |
| Logili.Application | Use cases, orchestration and ports |
| Logili.Infrastructure.Catalog, Crm, Delivery, Reporting | Separate Core adapters and schema-specific contexts |
| Logili.Infrastructure.Tracking | Dedicated tracking database and context |
| Logili.Presentation | HTTP mappings and transport concerns |
| Logili.Api | Public catalogue and staff composition root |
| Logili.Tracking.Api | Independently deployed analytics intake |
| Logili.Worker | Durable work processing and maintenance |
| Logili.ArchitectureTests | Dependency and controller checks |
| Logili.UnitTests | Policy and use case tests |
| Logili.IntegrationTests | Host and SQL integration scenarios |
| apps/web | Public Next.js App Router client |
| apps/admin | React and Vite staff client |

Feature sequence after scaffold: catalogue persistence and API, public discovery, consent and tracking, verified lead intake, sales operations, reports and deployment. Keep each checkpoint buildable.

## Production architecture review gates

ADRs 002–007 govern persistence and operations. The solution enforces adapter references and tests whole-paise money. Before enabling features, demonstrate each gate against the relevant deployed dependencies.

1. Deploy separate Core and Tracking databases using migration bundles. Verify grants, restricted tracking credentials and atomic rollback across Core contexts.
2. Prove denied consent, revocation during backlog processing, batch deduplication and submission while Tracking is down.
3. Exercise concurrent proof claims, independent OTP budgets, conflicting payloads, uncertain commits and client disconnects.
4. Verify Entra role and resource checks, multi-instance send limits and authorized exports.
5. Race worker claims and test stale acknowledgement, dead letters, replay, summary freshness and a complete distributed trace.
6. Measure peak intake including time intervals, concurrent search and recovery before adding infrastructure.

### M1 · Database
Local deployment scripts and isolated SQL fixtures added. See [local demo](docs/local-demo.md). SQL execution is delegated to the database CI job.

### M2 · Catalogue
MVC search and detail APIs with bounded EF Core projections and a live SQL smoke check in CI.

### M3 · Public website
Server-rendered city discovery, search and property pages. Six AI-generated architectural illustrations were produced for Logili and stored locally. No external photos or runtime image service.

### M4 · Activity
First-party analytics grant, withdrawal, structured events, restricted staff read and active-time estimates. Consent reads use the tracking primary. For local use individual immutable signals replace a batch transport.

### M5 · Callback request
Unverified receipt, explicit response permission, optional isolated session link and transactionally protected request retries. The Core command uses a locked key range and a unique index. Its only catalogue access is a published-listing check.

### M6 · Staff authentication
Single development-only operator, local secret, CSRF tokens and 30-minute revocable session. Run the staff client on 127.0.0.1:5173/staff/.

### M7 · Staff workflow
Protected inbox, notes, statuses, session inspection and deterministic per-property priority. Sessions are capped at 100 rows and detail at 500 events in the local demo.

### M8 · Local demo and acceptance
The startup script builds both frontends and the solution. CI includes SQL integration, browser journeys, screenshots and a persistence check. Local browser checks using fixture APIs verify presentation separately. SQL-backed evidence belongs to the database job. Production gates remain open.

### Acceptance follow-up
Added a controlled-clock staff expiry and denied-write test. The buyer client allowlists filter values before transmission and prompts again when a browser grant is missing.
