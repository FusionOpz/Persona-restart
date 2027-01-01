# Architecture Decision Records

Significant Persona architecture decisions are recorded here. Each ADR states its context, decision,
consequences and status (`Proposed`, `Accepted`, `Superseded by ADR-NNNN`). Change a decision by adding a new
ADR that supersedes the old one; do not rewrite accepted history.

| ADR | Title | Status |
|---|---|---|
| [0001](0001-clean-slate-modular-monolith.md) | Clean-slate restart as a .NET 10 modular monolith | Accepted |
| [0002](0002-inference-provider-abstraction.md) | Inference provider contracts, routing and KoboldCpp-first integration | Accepted |
| [0003](0003-postgresql-ef-core-persistence.md) | PostgreSQL + EF Core 10 persistence and migration strategy | Accepted |
| [0004](0004-durable-generation-jobs.md) | Durable PostgreSQL-backed generation jobs | Accepted (design); implementation in P1 |
| [0005](0005-private-asset-storage.md) | Private asset storage behind `IAssetStore` | Accepted (design); implementation in P1 |
| [0006](0006-memory-scoping.md) | Memory scoping enforced before semantic ranking | Proposed; implementation in P5 |
| [0007](0007-build-tooling-and-validation.md) | Build tooling, package management and validation workflow | Accepted |

## Template

```markdown
# ADR-NNNN: Title

- **Status:** Proposed | Accepted | Superseded by ADR-NNNN
- **Date:** YYYY-MM-DD
- **Requirements:** FR/NFR IDs

## Context
## Decision
## Consequences
## Verification
```
