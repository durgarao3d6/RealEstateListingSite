# Logili contributor instructions

**First release** — Follow the [MVP scope](docs/mvp-scope.md) for the local demonstration. Capture unverified enquiries without OTP or paid integrations. Verified leads, external messaging and production identity are later milestones.

Read PLAN.md and README.md first. Check git status and existing migrations. Preserve other contributors’ work. Implement a working vertical slice per commit. Update the plan with gaps and record actual verification. Never report a passing test based on a static review.

## Product and design
Keep the name Logili (లోగిలి), Concept B. Use an original courtyard mark, editorial serif headings, sans controls, #FAF8F3 lime plaster, #243D32 leaf and #A34830 clay. Let architecture, people’s needs and locality lead. Use regional art and copy without moving controls. Prefer real or original imagery, square corners, fine rules and breathing room. Avoid generic gradients, glass, badges everywhere, fake urgency and dead buttons. Keep price, area and location legible on mobile. Check keyboard, contrast, loading, error and empty states at phone and desktop sizes. Distinguish illustrative material from property evidence.

## Engineering
Keep public discovery server rendered in Next.js and the CRM in React. Domain logic belongs in ASP.NET Core modules. Use SQL Server for authoritative data, versioned migrations and repeatable fictional seed data. Avoid cross-module writes outside explicit use cases. Keep APIs stateless, reads bounded, prices in INR and timestamps UTC. Cache only public data. Keep telemetry off the enquiry critical path. Use durable delivery, bounded retries and idempotent events. Document new dependencies and scaling assumptions.

## Trust and verification
Default optional tracking off. Keep analytics, journey association and outreach distinct. Browser continuity never authenticates a person. No fingerprinting, contact enrichment, raw form capture or real messaging in demos. Restrict staff endpoints and never commit secrets or personal data. Test denied access, withdrawal, duplicate delivery, failed dependencies and persistence. Run builds, integration smoke and browser flows where available. Report unavailable checks and avoid capacity claims without measurements.

Do not implement OTP, including simulation, in the MVP. Apply the verified-contact PRD rules only in the later verification phase. Keep deduplication transactional, enforce agent scope in every query, and keep opt-out compatible with enquiry. Preserve enquiry and change history. Never infer verified identity from an analytics cookie.

## Scaffold first
Start from backend/Logili.sln. Add projects through the SDK and register them in the solution before implementing new features. Never place loose C# files at backend root. Domain and Contracts have no infrastructure references. Application depends only on Domain. Infrastructure implements application ports. Presentation references Application and Contracts and provides shared HTTP configuration and mappings. Keep the two API hosts and worker as composition roots. Test through project references. Keep public and staff UIs independently buildable, strict TypeScript projects. Verify a clean scaffold build before adding features.

## Required architecture decision
Read [the current architecture guide](docs/backend-architecture.md), [ADR 002](docs/decisions/002-module-boundaries.md) and [ADR 001](docs/decisions/001-controller-clean-architecture.md) and [prd.md](prd.md) before changes. Both APIs use controller-based MVC. Never map inline endpoints. Keep Program.cs limited to startup. Use separate files for controller, request, response, handler, domain policy and adapter. Organize each layer by capability. Controllers cannot reference SQL or infrastructure types. New domain rules require unit tests. Run dotnet build and dotnet test against backend/Logili.sln plus both client builds. Check changed dependencies against Logili.ArchitectureTests. Do not suppress failures or weaken boundaries to ship a feature.

## Review amendments
Read [ADR 008](docs/decisions/008-local-mvp.md) first. It takes precedence for local MVP deviations from ADRs 002–007. Keep prd.md and docs/backend-architecture.md aligned with shipped behaviour. Preserve the original brief in docs/archive. No shared Infrastructure project or cross-adapter references. Keep references explicit. Tracking.Api must never reach Core adapters or credentials. Use whole paise in Domain. Before adding persistence, verify grants, per-context migration deployment and cross-context enlistment on SQL Server. Do not treat empty contexts or architecture tests as proof of database isolation. When verification is introduced, keep OTP attempts independent of enquiry rollback. Never place network delivery in a retryable transaction.
