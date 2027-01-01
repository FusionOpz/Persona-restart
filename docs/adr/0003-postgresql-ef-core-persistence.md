# ADR-0003: PostgreSQL + EF Core 10 persistence and migration strategy

- **Status:** Accepted
- **Date:** 2027-01-01
- **Requirements:** NFR-03, NFR-08; Outline §7; P0 "new database migration strategy"

## Context

Persona needs transactional storage for user-owned records, revisions and durable jobs. The old database is not
migrated. P0 needs a proven migration pipeline without inventing entities before the milestones that own them.

## Decision

1. **PostgreSQL 17** with **EF Core 10.0.16** and **Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4**. Npgsql 10.0.4
   requires EF Core `[10.0.15, 11.0.0)`, so EF stays on the 10.0.x line.
2. A single `PersonaDbContext` in `Persona.Infrastructure/Persistence`. All tables live in the `persona` schema.
   The migration history table is `persona.__ef_migrations_history`.
3. **Baseline migration `InitialBaseline`** only ensures the schema. P0 has **no entities**. The first tables
   (characters, appearance revisions, avatar assets, generation jobs) arrive with P1, each with its own reviewed
   migration. The naming convention for new tables (for example snake_case) is decided with the first entity.
4. **Migrations are applied deliberately, never implicitly at startup:**
   - Development: `dotnet ef database update --project src/Persona.Infrastructure --startup-project src/Persona.Infrastructure`
     (the design-time factory reads `ConnectionStrings__Persona`).
   - Deployment: a reviewed idempotent script (`dotnet ef migrations script --idempotent`) or a migration bundle.
   - `/health/ready` returns 503 while migrations are pending, so an unmigrated instance is never reported ready.
5. The connection string `ConnectionStrings:Persona` comes from user secrets or the environment. The app starts
   without it, and readiness reports the missing setting.
6. Local PostgreSQL comes from `docker-compose.yml` (loopback-only, port 5434 by default). Integration tests use
   throwaway Testcontainers instances and never a developer's database.
7. pgvector is deferred to P5. At that point the compose and test images switch to a pgvector-enabled image.

## Consequences

- `HasPendingModelChanges` is checked in unit tests and by `dotnet ef migrations has-pending-model-changes` in
  `scripts/validate.ps1`, so model edits without a migration fail validation.
- EF Core logs one failed history-table query when it checks an empty, unmigrated database. This is expected.
- Every schema change needs up/down review and a Testcontainers test before merge.

## Verification

`MigrationModelTests` (unit). `DatabaseMigrationTests` (Testcontainers): the baseline applies, re-applying is a
no-op, and readiness fails until migrations are applied. This P0 session also ran `dotnet ef database update`
against a disposable `docker compose` PostgreSQL instance.
