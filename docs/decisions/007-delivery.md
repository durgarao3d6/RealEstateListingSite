# ADR 007 · Leased work, replay and operational evidence

> Release note. This record describes the original decision or production target. See [ADR 008](008-local-mvp.md) for the implemented MVP and exceptions.

**Accepted design, pending implementation.** Use at-least-once processing. Core owns its notification outbox and Tracking owns an engagement outbox in its own database. Both append alongside the change that caused them. Do not write to two databases in one business transaction.

## Claim protocol

Persist a stable message ID, type, version, creation time, next eligible time, attempt count, state, lease token and expiry. Index eligible time and ID. Include an aggregate revision and trace context where applicable.

1. In a short local transaction select a bounded ordered batch of due pending rows or expired leases and conditionally update them to Leased. Use an atomic SQL Server UPDATE with OUTPUT and locking reads using UPDLOCK and READPAST. Validate isolation settings including READ_COMMITTED_SNAPSHOT in integration tests. Consume returned claims only after commit.
2. Assign a fresh token and 60-second lease using database UTC time. Increment attempts at claim. Release locks before network calls. Renew only by matching the current token. Stop work when renewal fails.
3. Acknowledge or reschedule only when the current unexpired token matches. A stale worker may never mark a newer claim complete. Use a stable provider delivery key. Reconcile unknown provider outcomes if the provider cannot deduplicate.
4. Retry transient errors with exponential backoff and jitter, starting at five seconds and capped at 15 minutes. Move permanent errors and exhausted messages to DeadLetter after at most eight claims, including expired final leases. Alert an operator. Retain a sanitized reason and require an audited replay using the same logical ID after repair.

## Engagement to score

The tracking worker commits summaries plus an engagement outbox entry. A restricted bridge revalidates the consent revision, then commits a unique inbox entry and score projection together in Core. Only newer aggregate revisions can change the projection. Acknowledge the tracking message afterwards. A crash between commits repeats the delivery safely. Withdrawal blocks use of stale projections and triggers removal. Apply the same inbox discipline to reporting summaries. Never silently discard unmatched revisions.

## Observability and reporting

Instrument both APIs, EF operations and worker activities with OpenTelemetry. Persist validated W3C traceparent and tracestate fields with outbox records. Start a consumer span with the propagated context or links for batches. Never copy arbitrary baggage, OTPs or customer fields. Use low-cardinality dimensions such as host, operation and outcome.

| Signal | Definition and action |
| --- | --- |
| Intake lag | Age of oldest accepted unprocessed batch. Check worker capacity and SQL contention. |
| Oldest pending outbox age | Time since creation of oldest unfinished message, including leases and retries. Inspect delivery failures. |
| Enquiry p95 | 95th percentile from submission arrival to durable receipt response. Compare with SQL waits and retries. |
| Dead letters and expired leases | Count by type and reason. Investigate poison payloads and long handlers. |
| Summary freshness | Age of last applied source watermark. Display it with reports. |

Build daily funnel, campaign and agent summaries in the reporting schema from versioned events. Avoid full activity scans on transactional request paths. Prefer a read replica when reporting competes with OLTP after projection and indexing. Preserve cohort and consent definitions when rebuilding.

Before production, exercise two competing workers, lease expiry during delivery, poison records, replay, brokerless recovery and a trace spanning API, commit, claim and acknowledgement.
