# ADR-0001: Clean-slate restart as a .NET 10 modular monolith

- **Status:** Accepted
- **Date:** 2027-01-01
- **Requirements:** Charter §2, §4, §6; Outline §6; P0

## Context

Persona is being restarted. The earlier implementation and its database are not the baseline. This repository
(`FusionOpz/Persona-restart`) contained only governing documents at the start of P0 (commit `a76fcaa`), so no
legacy code needed to be quarantined or removed. Some documents still used wording from an earlier
"audit and preserve the existing solution" plan.

## Decision

1. **Clean slate.** No old Persona source, schema or data is imported or migrated. Git history is kept as an
   archive. Old code may be consulted for ideas only and never dictates the new architecture.
2. **Modular monolith** in one solution, `Persona.slnx`, with exactly these projects:

   | Project | Responsibility | May reference |
   |---|---|---|
   | `Persona.Domain` | Entities, value objects, invariants. No EF, HTTP, Blazor or provider types. | — |
   | `Persona.Application` | Use cases, policies, provider contracts (`IChatInferenceProvider` …), routing options. | Domain |
   | `Persona.Infrastructure` | EF Core/PostgreSQL, provider adapters and probes, health checks, DI wiring. | Application |
   | `Persona.Web` | Blazor Web App (interactive server), endpoints, composition root. | Infrastructure |
   | `Persona.Tests` | Fast unit tests with no external dependencies. | Domain, Application, Infrastructure |
   | `Persona.IntegrationTests` | In-process web host, disposable PostgreSQL, opt-in live provider checks. | Web |

3. Logical subsystems (Characters, Conversations, Visual, Memory …) are **feature folders** inside these
   assemblies. They are not separate projects.
4. No `Persona.Worker` project until a separate process is justified. Durable jobs start as a hosted service
   (ADR-0004).
5. Blazor uses **interactive server** rendering. It is registered from P0; the P0 status page itself uses static
   SSR with streaming rendering.

## Consequences

- Dependencies point inward only. Reviewers reject Domain/Application references to EF Core, HTTP payload types
  or provider SDKs.
- Splitting an assembly or process later requires a new ADR with a measured reason.
- The charter, technology stack and requirements outline were amended to remove "preserve existing
  code/data" wording. See the CHANGELOG entry for P0.

## Verification

`dotnet build Persona.slnx -warnaserror` enforces the project graph; the project references are listed in each
`.csproj`.
