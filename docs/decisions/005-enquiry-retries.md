# ADR 005 · Verified enquiries, replay and uncertain commits

> Release note. This record describes the original decision or production target. See [ADR 008](008-local-mvp.md) for the implemented MVP and exceptions.

**Accepted design, pending SQL integration tests.** A challenge authorizes one submission. A request key identifies repetitions of that submission. The verified contact identifies a potential existing lead. These are three different keys.

## Verification is an independent committed operation

Issue a random challenge ID for one contact and purpose. Keep the verification secret separate from the ID. Require a protected, purpose-bound proof for receipt access. Use short expiry, no plaintext OTP logs and a limited number of guesses. Each attempt has a stable operation ID and an input digest protected by a server key. A changed guess cannot reuse an old operation ID. Serialize checks on the challenge row. Record the attempt and decrement the remaining budget atomically, even on invalid codes. Commit before returning an invalid result. An internal retry must count once. A successful attempt closes code verification and produces a single-use submission proof. A lost response can be recovered only with the same authenticated challenge session. The later enquiry transaction cannot roll back the attempt count. Apply [abuse controls](006-staff-access.md) even when no analytics cookie exists.

## Atomic claim and receipt

For every anonymous enquiry use the verified challenge ID as scope. Bind the proof to the challenge, purpose and contact. A bare challenge ID or browser cookie never authorizes a lookup. Require a high-entropy client request key. Store a keyed fingerprint of canonical business fields including listing, requested time, message and permitted contact intent. Exclude transient transport fields and secrets.

1. Authenticate the proof or its bounded retry credential, validate the shape and establish an independent command deadline. A consumed proof permits only a matching receipt lookup during the retry window.
2. In the Core transaction **insert** a receipt with status InProgress under a unique index on `(ChallengeId, RequestKey)`. Do not decide ownership with a preceding SELECT. A concurrent insert waits, succeeds after rollback or encounters the unique constraint. The in-progress row is intentionally uncommitted. Lock timeout means retry later with the same key.
3. For the winner, validate availability, conditionally consume one unexpired proof and require exactly one affected row. A different request key cannot consume that same proof. Resolve the normalized verified contact under a separate unique constraint. For conflicting identity evidence, route to review. Keep the lead, enquiry, assignment, outbox and completion receipt in one transaction.
4. On a receipt uniqueness collision roll back, discard that context and load the committed receipt from the primary. Authenticate access again. Return the original minimal response if fingerprints match, otherwise return 409. Distinguish this constraint from contact conflicts. A concurrent contact insert requires retrying the full unit of work. Never treat every unique-key exception as a successful replay.
5. On rollback there is no visible claim. On commit the visible receipt is complete. Retain receipts beyond the supported retry window. Expired proofs cannot create new work. A genuinely new enquiry needs a new challenge.

## EF Core and cancellation

When SQL retry is enabled with `EnableRetryOnFailure`, obtain `Database.CreateExecutionStrategy()` and run the complete user transaction inside its `ExecuteAsync` delegate. Each execution builds fresh contexts, a shared connection and one new transaction as in [ADR 002](002-module-boundaries.md). Generate stable operation IDs outside the delegate. Keep provider calls outside retries. An uncertain commit requires a fresh primary read of the scoped receipt before retrying. If no result can be established within budget, return a temporary failure with same-key retry guidance. Never report a definite rollback from a broken connection. An equivalent execution strategy with a committed-receipt verification callback is acceptable.

| Operation | Cancellation boundary |
| --- | --- |
| Search and dashboard reads | Pass RequestAborted through the query. |
| Verification attempts and OTP reservation | Honor disconnect before acceptance. Once processing starts finish the bounded attempt or quota transaction. |
| Enquiry, assignment and revocation | Honor disconnect during validation. From claim through commit use a bounded server deadline independent of RequestAborted. Reconcile uncertain results. |
| Tracking batch | Allow cancellation before durable work begins. Once claimed finish within a server budget and deduplicate retries. |
| Worker | Stop claiming on shutdown. Finish within grace or let the lease expire. |

**Testing gate.** Race identical and conflicting payloads, different keys on one proof and concurrent new challenges on the same contact. Drop the connection immediately before and after commit. Force a failure after verification. Assert a single attempt per guess, one enquiry per accepted proof, one outbox entry and a stable receipt.

[EF Core execution strategies and commit verification](https://learn.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency)
