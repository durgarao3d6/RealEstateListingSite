# Logili contributor instructions

Read PLAN.md and README.md first. Check git status and existing migrations. Preserve other contributors’ work. Implement a working vertical slice per commit. Update the plan with gaps and record actual verification. Never report a passing test based on a static review.

## Product and design
Keep the name Logili (లోగిలి), Concept B. Use an original courtyard mark, editorial serif headings, sans controls, #FAF8F3 lime plaster, #243D32 leaf and #A34830 clay. Let architecture, people’s needs and locality lead. Use regional art and copy without moving controls. Prefer real or original imagery, square corners, fine rules and breathing room. Avoid generic gradients, glass, badges everywhere, fake urgency and dead buttons. Keep price, area and location legible on mobile. Check keyboard, contrast, loading, error and empty states at phone and desktop sizes. Distinguish illustrative material from property evidence.

## Engineering
Keep public discovery server rendered in Next.js and the CRM in React. Domain logic belongs in ASP.NET Core modules. Use SQL Server for authoritative data, versioned migrations and repeatable fictional seed data. Avoid cross-module writes outside explicit use cases. Keep APIs stateless, reads bounded, prices in INR and timestamps UTC. Cache only public data. Keep telemetry off the enquiry critical path. Use durable delivery, bounded retries and idempotent events. Document new dependencies and scaling assumptions.

## Trust and verification
Default optional tracking off. Keep analytics, journey association and outreach distinct. Browser continuity never authenticates a person. No fingerprinting, contact enrichment, raw form capture or real messaging in demos. Restrict staff endpoints and never commit secrets or personal data. Test denied access, withdrawal, duplicate delivery, failed dependencies and persistence. Run builds, integration smoke and browser flows where available. Report unavailable checks and avoid capacity claims without measurements.

Follow the PRD revision in PLAN.md. Treat simulated OTP as demo-only. Keep deduplication transactional, enforce agent scope in every query, and keep opt-out compatible with enquiry. Preserve enquiry and change history. Never infer verified identity from an analytics cookie.

## Scaffold first
Start from backend/Logili.sln. Add projects through the SDK and register them in the solution before implementing new features. Never place loose C# files at backend root. Domain and Contracts have no infrastructure references. Application depends on those two. Infrastructure implements application ports. Presentation maps HTTP to use cases. Keep the two API hosts and worker as composition roots. Test through project references. Keep public and staff UIs independently buildable, strict TypeScript projects. Verify a clean scaffold build before adding features.
