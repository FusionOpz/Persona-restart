# Persona

Persona is an original, character-first conversational AI platform. Users will create distinctive characters
with AI-generated avatars, talk to them through selectable user personas, and see scene images appear
automatically during conversations. Persona is inspired by the core experience of character-chat apps, but it
has its own interface and architecture.

> **Current state: milestone P0 (clean-slate foundation).** This build contains the web host, database plumbing,
> provider contracts and read-only provider diagnostics. **No AI features are implemented yet.** See
> [`docs/PHASED_MILESTONE_PLAN.md`](docs/PHASED_MILESTONE_PLAN.md).

## Repository layout

```
Persona.slnx
src/
  Persona.Domain/          Entities and invariants (no EF/HTTP/UI dependencies)
  Persona.Application/     Use cases, policies, provider contracts (Inference/)
  Persona.Infrastructure/  EF Core + PostgreSQL, provider adapters/probes, health checks, DI
  Persona.Web/             Blazor Web App (interactive server), endpoints, composition root
tests/
  Persona.Tests/             Unit tests (no external dependencies)
  Persona.IntegrationTests/  In-process web host, Testcontainers PostgreSQL, opt-in live provider tests
docs/                      Charter, requirements, technology stack, milestone plan, ADRs
scripts/                   validate.ps1 (CI-equivalent checks), Test-KoboldCpp.ps1 (provider verification)
config/                    Non-secret configuration samples
```

## Prerequisites

| Tool | Notes |
|---|---|
| .NET 10 SDK (10.0.100+) | `global.json` rolls forward to a newer installed SDK; projects target `net10.0`. |
| Docker Desktop | Development PostgreSQL (`docker compose`) and PostgreSQL integration tests (Testcontainers). |
| KoboldCpp (Windows) | Primary text **and** image provider. Started and managed by you, outside Persona. |
| Ollama in WSL2 | **Optional.** Disabled by default; Persona runs without it. |

## Quick start (Windows 11, PowerShell)

```powershell
# 1. Tools and packages
dotnet tool restore
dotnet restore Persona.slnx

# 2. Development PostgreSQL (loopback only, port 5434 by default)
Copy-Item .env.example .env        # then set PERSONA_POSTGRES_PASSWORD in .env
docker compose up -d --wait

# 3. Connection string via user secrets (never commit credentials)
dotnet user-secrets set "ConnectionStrings:Persona" "Host=127.0.0.1;Port=5434;Database=persona;Username=persona;Password=<your .env password>" --project src/Persona.Web

# 4. Apply migrations (deliberate step; the app never migrates itself)
$env:ConnectionStrings__Persona = "Host=127.0.0.1;Port=5434;Database=persona;Username=persona;Password=<your .env password>"
dotnet ef database update --project src/Persona.Infrastructure --startup-project src/Persona.Infrastructure

# 5. Run
dotnet run --project src/Persona.Web --launch-profile http
```

Open <http://localhost:5104>. The status page shows the application, PostgreSQL and provider diagnostics.

| Endpoint | Meaning |
|---|---|
| `GET /health` | Liveness: the process is serving requests. No dependencies are checked. |
| `GET /health/ready` | Readiness: PostgreSQL is configured, reachable and fully migrated (503 otherwise). |

Inference providers are deliberately **not** part of readiness. Persona stays up and reports provider problems
instead.

## Configuration

Non-secret defaults are in `src/Persona.Web/appsettings.json`. Secrets go in user secrets
(`config/user-secrets.example.json` shows the shape) or in environment variables such as
`ConnectionStrings__Persona` and `Inference__KoboldCpp__ApiKey`.

| Key | Default | Notes |
|---|---|---|
| `ConnectionStrings:Persona` | *(none)* | Required for readiness. |
| `Inference:KoboldCpp:Enabled` / `BaseUrl` | `true` / `http://127.0.0.1:5001/` | Primary text + image provider. |
| `Inference:KoboldCpp:ApiKey` | *(none)* | KoboldCpp `--password`. It does **not** protect image endpoints. |
| `Inference:Ollama:Enabled` / `BaseUrl` | `false` / `http://127.0.0.1:11434/` | Optional WSL2 provider. |
| `Inference:Routing:{Conversation,MemoryExtraction,Embedding,AvatarImage,SceneImage}` | KoboldCpp (Embedding unrouted) | Validated at startup: unknown or disabled providers, and image operations routed to Ollama, stop the app. |

### Provider security

- **Never expose KoboldCpp to untrusted networks.** Its `--password` does not protect the image endpoints. Bind it
  to `127.0.0.1` or a private network and restrict it with the Windows firewall. Only Persona's authenticated
  server-side gateway should reach it.
- Provider URLs come from configuration only. Persona never accepts inference URLs from users, does not follow
  redirects, and bypasses system proxies for provider calls.
- If Persona.Web runs in a container, `127.0.0.1` is the container itself, not the Windows host. Configure an
  explicitly reachable host address and verify it.
- For Ollama in WSL2, verify that Windows-to-WSL localhost forwarding works (`curl http://127.0.0.1:11434/api/version`).
  Do not hard-code transient WSL IP addresses.

## Validation

```powershell
pwsh ./scripts/validate.ps1          # restore, format check, build -warnaserror, tests, EF model check
```

Or run the steps individually:

```powershell
dotnet restore Persona.slnx
dotnet format Persona.slnx --verify-no-changes
dotnet build Persona.slnx -warnaserror
dotnet test Persona.slnx
```

- PostgreSQL integration tests start a disposable `postgres:17` container through Testcontainers. Without Docker
  they are skipped locally. Use `validate.ps1 -RequireDocker` (as CI does) to make a missing Docker engine a failure.
- Tests run on Microsoft.Testing.Platform (xUnit v3), configured in `global.json`.

### Live provider checks (opt-in, uses your local models and GPU)

```powershell
pwsh ./scripts/Test-KoboldCpp.ps1                      # read-only: version, text model, image model
pwsh ./scripts/Test-KoboldCpp.ps1 -IncludeGeneration   # + chat, streaming chat, txt2img, img2img / image edits (256x256)

$env:PERSONA_LIVE_KOBOLDCPP_URL = "http://127.0.0.1:5001/"
$env:PERSONA_LIVE_OLLAMA_URL    = "http://127.0.0.1:11434/"
dotnet test tests/Persona.IntegrationTests --filter-class Persona.IntegrationTests.LiveProviderSmokeTests
```

Generated test images are written to `artifacts/provider-checks/` (git-ignored).

## Database migrations

```powershell
# Add a migration after changing the EF model (no database needed)
dotnet ef migrations add <Name> --project src/Persona.Infrastructure --startup-project src/Persona.Infrastructure --output-dir Persistence/Migrations

# Produce a reviewed, idempotent deployment script
dotnet ef migrations script --idempotent --project src/Persona.Infrastructure --startup-project src/Persona.Infrastructure
```

See [ADR-0003](docs/adr/0003-postgresql-ef-core-persistence.md) for the migration strategy.

## Documentation

- [Project charter](docs/PROJECT_CHARTER.md): product intent and settled direction
- [Outline and requirements](docs/PROJECT_OUTLINE_AND_REQUIREMENTS.md): FR/NFR IDs and acceptance tests
- [Technology stack](docs/TECHNOLOGY_STACK.md)
- [Phased milestone plan](docs/PHASED_MILESTONE_PLAN.md): the P0 checklist and what remains before P1
- [Architecture decision records](docs/adr/README.md)
- [Changelog](CHANGELOG.md)

Model and checkpoint licences differ. Review commercial-use terms for every GGUF/image model before any public
or commercial use (NFR-11).
