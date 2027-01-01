# Changelog

All notable changes to Persona are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Milestones are defined in `docs/PHASED_MILESTONE_PLAN.md`.

## [Unreleased] - P0 clean-slate foundation

### Added
- `Persona.slnx` with `Persona.Domain`, `Persona.Application`, `Persona.Infrastructure`, `Persona.Web` (Blazor Web
  App, interactive server), `Persona.Tests` and `Persona.IntegrationTests`, all targeting `net10.0` (ADR-0001).
- Shared build settings: `Directory.Build.props` (nullable, analyzers pinned to level 10.0, code style enforced
  in the build), `Directory.Packages.props` (central package management), `.editorconfig`, `global.json`
  (SDK and Microsoft.Testing.Platform runner), and `dotnet-tools.json` (`dotnet-ef` 10.0.16) (ADR-0007).
- Application-boundary inference contracts: `IChatInferenceProvider`, `IImageGenerationProvider`,
  `IEmbeddingProvider`, `IProviderHealthCheck`, `InferenceException`/`InferenceErrorCategory`, and per-operation
  `InferenceRoutingOptions` with startup validation (ADR-0002).
- Read-only KoboldCpp and Ollama diagnostic probes, configured separately as `Inference:KoboldCpp` and
  `Inference:Ollama` (Ollama disabled by default). The probes use hardened HTTP clients: no redirects, no proxy,
  bounded responses.
- `PersonaDbContext` (PostgreSQL, `persona` schema), the `InitialBaseline` migration, a design-time factory, and a
  readiness check that fails when the database is unconfigured, unreachable or has pending migrations (ADR-0003).
- Job lifecycle rules (`GenerationJobLifecycle`) for the durable job design (ADR-0004).
- Status page (`/`), liveness (`/health`) and readiness (`/health/ready`) endpoints.
- `docker-compose.yml` for loopback-only development PostgreSQL 17, `.env.example`, and
  `config/user-secrets.example.json`.
- `scripts/validate.ps1` (same steps as CI), `scripts/Test-KoboldCpp.ps1` (read-only probes plus optional live
  chat, streaming, txt2img and img2img checks), and a GitHub Actions CI workflow.
- Tests: 42 unit tests, 9 integration tests (in-process host plus Testcontainers PostgreSQL), and 2 opt-in live
  provider smoke tests.
- Documentation: `README.md`, `docs/PHASED_MILESTONE_PLAN.md`, and ADRs 0001–0007.

### Changed
- `docs/PROJECT_CHARTER.md` (§2.10, P0 roadmap, §9.4) and `docs/TECHNOLOGY_STACK.md` (UI row, CI row, P0 checklist
  item 5, workflow): replaced the old "inventory/preserve the existing solution and data" wording with the
  clean-slate decision (ADR-0001). Compatibility and data-protection duties now apply to data created by the new
  implementation. `.github/copilot-instructions.md` and `docs/PROJECT_OUTLINE_AND_REQUIREMENTS.md` were already
  consistent and are unchanged.

### Verified (2027-01-01, Windows 11 workstation, .NET SDK 11.0.101 building `net10.0` on runtime 10.0.16)
- `dotnet restore Persona.slnx`, `dotnet format Persona.slnx --verify-no-changes`,
  `dotnet build Persona.slnx -warnaserror` (0 warnings) and `dotnet test Persona.slnx` (51 passed, 2 skipped)
  all succeeded.
- `dotnet ef database update` applied `InitialBaseline` to a disposable `docker compose` PostgreSQL 17, and the web
  host reported `/health/ready` Healthy.
- Live KoboldCpp 1.126.2: version and text model probes passed, and non-streaming and streaming chat succeeded.
  **txt2img returned empty images (`total_img_gens=0`)**, most likely VRAM exhaustion with a 27B text model
  loaded, so img2img was not reached.
- Live Ollama 0.40.26 (optional) reachability probe passed.

- Re-check after a KoboldCpp reconfiguration: txt2img succeeded (valid PNG, about 7.1 s).
  `/sdapi/v1/img2img` returned empty images, while `/v1/images/edits` with a reference image succeeded (about
  7.7 s). Later image requests then all returned empty output.
- `scripts/Test-KoboldCpp.ps1` now checks `/v1/images/edits` as a second reference-generation path, reports
  reasoning-stream chunks, and fails on empty images instead of reporting 0-byte "success".

- GitHub Actions CI (ubuntu, .NET 10 SDK, PostgreSQL tests required) passed on the P0 pull request.

### Known issues
- KoboldCpp image generation is not yet repeatable on the current GPU/model configuration (P0-11, blocks P1).
- The .NET 10 SDK is not installed on the workstation; `global.json` rolls forward to the installed SDK 11. CI
  uses the .NET 10 SDK.
