# ADR-0007: Build tooling, package management and validation workflow

- **Status:** Accepted
- **Date:** 2027-01-01
- **Requirements:** Outline §12; Copilot instructions §5, §10

## Decision

| Concern | Choice | Rationale |
|---|---|---|
| Target framework | `net10.0` for every project (`Directory.Build.props`) | Charter baseline (.NET 10 LTS). |
| SDK pin | `global.json` `10.0.100` with `rollForward: latestMajor` | The primary workstation currently has only the .NET 11.0.101 SDK installed (with the .NET 10 runtime). `latestMajor` lets it build `net10.0`, and CI uses the .NET 10 SDK. Tighten to `latestFeature` once every machine has a .NET 10 SDK. |
| Analyzers | `AnalysisLevel=10.0`, `AnalysisMode=Recommended`, `EnforceCodeStyleInBuild`, nullable enabled | The pinned analysis level keeps newer SDKs from silently adding warnings. CI builds with `-warnaserror`. |
| Formatting | `.editorconfig` with `dotnet format --verify-no-changes` | One style, checked in CI. |
| Packages | Central package management (`Directory.Packages.props`) | Six projects share EF/ASP.NET/test versions; one place to pin and review upgrades. |
| Local tools | `dotnet-tools.json` pins `dotnet-ef` 10.0.16 | Reproducible migrations. |
| Tests | xUnit v3 (`xunit.v3` 4.0.4) on **Microsoft.Testing.Platform**, opted in through `global.json` `test.runner` | xUnit v3 4.x only supports MTP, and VSTest is no longer supported by MTP on .NET 10+ SDKs. `dotnet test Persona.slnx` works unchanged. |
| Web tests | `Microsoft.AspNetCore.Mvc.Testing` 10.0.16 | The real pipeline runs in-process. |
| Database tests | `Testcontainers.PostgreSql` 4.17.0 (`postgres:17`) | A disposable, real PostgreSQL. Skipped without Docker locally; CI sets `PERSONA_REQUIRE_DOCKER_TESTS=true` so a missing Docker engine fails the build. |
| Live provider tests | Opt-in through `PERSONA_LIVE_KOBOLDCPP_URL` / `PERSONA_LIVE_OLLAMA_URL` | Normal runs and CI never depend on a GPU or local models. |
| CI | GitHub Actions `ubuntu-latest` (`.github/workflows/ci.yml`) | Restore, format, build, test (Docker available) and EF model check. |

## Validation commands

```powershell
dotnet tool restore
dotnet restore Persona.slnx
dotnet format Persona.slnx --verify-no-changes
dotnet build Persona.slnx -warnaserror
dotnet test Persona.slnx
# or everything at once:
pwsh ./scripts/validate.ps1
```
