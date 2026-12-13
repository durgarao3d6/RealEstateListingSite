# ADR 004 · Optional tracking and association

> Release note. This record describes the original decision or production target. See [ADR 008](008-local-mvp.md) for the implemented MVP and exceptions.

**Accepted design, pending implementation.** Tracking owns optional analytics and association grants. CRM owns transactional contact verification and outreach preferences. Never gate an enquiry on analytics.

| State | Intake decision | CRM consequence |
| --- | --- | --- |
| No record or declined | No optional token or event collection. Discard unsolicited events. | Verified forms still work. |
| Analytics only | Accept permitted structured events. | No personal timeline. |
| Analytics plus explicit association | Check current revision before each linked use. | Only an independently verified contact can initiate a link. |
| Withdrawn, expired or unavailable | Fail closed for collection and linked use. | Suppress derived signals and continue verified enquiry handling. |

Serve tracking through a same-origin proxy. On opt-in create a random grant in LogiliTracking with permitted purposes, notice version, revision, timestamps and expiry. Issue a short-lived signed, audience-bound token in a Secure HttpOnly SameSite cookie. Keep keys in managed secret storage, rotate them and validate origin and CSRF protection on state changes. Restrict CORS to approved origins. A signature demonstrates issuance and cannot establish a human identity or the truth of a click.

Check token expiry and signature locally. Perform one indexed grant lookup per batch on the tracking primary. Require the current revision and scope inside the intake transaction, serializing against revocation. Avoid stale positive caches. Return a retryable failure when the ledger is unavailable. Do not create a grant merely because the server received an event.

For linking, exchange a short-lived, single-use opaque receipt from verified CRM intake with explicit user permission. Keep the mapping to the lead in Core. An outbox message must contain neither contact details nor raw browsing history. Never automatically attach another customer's history on a shared device. Recheck the live revision through a restricted tracking service operation before applying derived signals or showing them to staff. Hide linked information if the check fails. The optional read must never block saving the enquiry.

Withdrawal increments the ledger revision, stops local capture, clears tokens and schedules unlinking and deletion of optional data. Fence pending batches and outbox replays by revision. Suppress old derived scores until recalculated. A delayed purge cannot reopen access. On restoration replay withdrawal records before serving data. Define approved retention windows, verified access/deletion handling and an exception process before launch.

**Evidence required.** Test fresh anonymous browsing, decline followed by OTP, mismatched token, shared browser, stale grant, outage, concurrent revocation, replay after withdrawal and cleanup after restoration.
