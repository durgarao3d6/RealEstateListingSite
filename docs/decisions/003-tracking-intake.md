# ADR 003 · Durable tracking intake

> Release note. This record describes the original decision or production target. See [ADR 008](008-local-mvp.md) for the implemented MVP and exceptions.

**Accepted design, pending implementation.** Start with a dedicated SQL Server database, LogiliTracking. A durable batch is the intake queue. No in-memory acknowledgement, second broker or direct CRM writes.

1. Aggregate visible and recently active intervals on the client. Flush on navigation, visibility changes and a bounded timer, initially 60 seconds. Keep interval identifiers stable across retries. Page-hide beacons are best effort, particularly on mobile. Missing tails stay unknown. Count all flushes in volume measurements.
2. Check the signed grant and authoritative ledger under [ADR 004](004-consent.md). Allowlist event types, bound timestamps, cap a batch at 50 events and 64 KiB, and limit requests and events per source. Reject invalid batches before storage.
3. Submit a set of rows in one local transaction. Deduplicate by grant and event ID with a unique index. Match payload digests on replay, reject conflicting reuse and reconcile unique-key races. Store event time and server receipt time separately. Return 202 only after durable commit. Return 429 with retry guidance on quota exhaustion and 503 on storage failure. Keep buyer actions independent.
4. Workers claim batches using [ADR 007](007-delivery.md). In one tracking transaction mark progress, update summaries and append an engagement-change outbox row. Use an opaque association reference, revision and minimal facts. The score consumer verifies permission, deduplicates and applies only newer revisions.

**Capacity gate.** Test 5,000 events/s with mixed batch sizes, dedicated pool limits, realistic retention, index maintenance, consent reads and worker activity. Measure from API arrival to durable acknowledgement, targeting p95 below 100 ms. Record event rate separately from HTTP request rate. Provision log space for backlog and maintenance. If sustained log I/O or fan-out constrains recovery after tuning, benchmark Event Hubs or Kafka against the same durability and consent tests and record a replacement ADR. No throughput guarantee follows from this choice.
