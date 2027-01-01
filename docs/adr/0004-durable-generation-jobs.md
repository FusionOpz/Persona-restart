# ADR-0004: Durable PostgreSQL-backed generation jobs

- **Status:** Accepted (design). The lifecycle rules are implemented in P0; persistence and the worker arrive in P1.
- **Date:** 2027-01-01
- **Requirements:** FR-04.7, FR-06.5, FR-06.6, FR-10.7, NFR-03, NFR-04, NFR-09, AT-08, AT-09, AT-16

## Context

Avatar and scene image generation take seconds to minutes on a shared local GPU. Chat must stay responsive. Jobs
must survive restarts, must not run twice, and must not flood the GPU.

## Decision

1. Jobs are rows in PostgreSQL, not an in-memory queue. Columns: id, owner, operation, request source,
   idempotency key (unique per owner), status, attempt count, max attempts, lease owner, lease expiry, next
   attempt time, timestamps, error category and message, provider, model, prompt-template version, and the
   resulting asset id.
2. The lifecycle is `Pending → Leased → Running → Succeeded | Failed | Cancelled` (`GenerationJobLifecycle` in
   `Persona.Domain/Jobs`):
   - an expired lease or a retryable failure returns `Leased`/`Running` to `Pending` with backoff;
   - terminal states are final, and a retry after a terminal state creates a new job that links the previous one.
3. Workers claim jobs with `SELECT … FOR UPDATE SKIP LOCKED` and a time-limited lease. Concurrency is capped per
   provider; the default is one image job at a time for a single shared GPU.
4. The worker starts as a .NET `BackgroundService` hosted in `Persona.Web`. A separate `Persona.Worker` needs
   measured justification (ADR-0001).
5. Completion and failure are published to the originating conversation, scene or Avatar Studio session. The UI
   shows progress, retry and cancel.

## Consequences

- P1 adds the `generation_jobs` table, the scheduler and the worker, with tests for duplicate submission, lease
  expiry and recovery after restart, cancellation, and bounded retries.
- Empty or invalid provider output (observed live in P0, ADR-0002) becomes a categorized failure, never a
  "succeeded" job without an asset.

## Verification

P0: `GenerationJobLifecycleTests`. P1: persistence and worker integration tests against PostgreSQL.
