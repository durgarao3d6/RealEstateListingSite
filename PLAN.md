# Logili delivery plan

1. Establish README, contributor guardrails and this plan.
2. Build the SQL Server catalogue, migrations, repeatable seed, .NET API and staff authentication. Verify restart and denied access.
3. Add separate event intake and workers, anonymous sessions, consent, scoring and transactional enquiries. Exercise replay and opt-out.
4. Build Concept B search, regional landing pages, listing detail, comparison and enquiry. Verify browser navigation on phones and desktop.
5. Build staff CRM, timeline, assignment, appointments, listing management and reporting. Verify the journey from anonymous search through follow-up.
6. Wire Compose, CI, tests and operator documentation. Rehearse from a clean volume.
7. Production gate. Measure search p95 below 400 ms and ingestion p95 below 100 ms under a documented load profile. Model 1M sessions/day, 30 events/session and 5k peak events/s. Measure queue lag, SQL locks, error rates and backup restoration. Scale workers and partition telemetry before splitting business services. Require privacy, accessibility and operational reviews before live traffic.

Use fictional data and simulated outreach throughout. Keep city-specific themes independent of navigation. Record delivered scope and deferred work in README.
