<#
.SYNOPSIS
    Runs the Persona validation workflow: the same steps CI runs.

.DESCRIPTION
    tool restore -> restore -> format verification -> build (warnings as errors) -> tests -> EF model check.
    PostgreSQL integration tests use Testcontainers and need Docker; without Docker they are skipped locally
    unless -RequireDocker is given. Live KoboldCpp/Ollama smoke tests only run when their PERSONA_LIVE_*
    environment variables are set (see README).

.EXAMPLE
    pwsh ./scripts/validate.ps1
.EXAMPLE
    pwsh ./scripts/validate.ps1 -RequireDocker -Configuration Debug
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [switch]$RequireDocker,

    [switch]$SkipFormat
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root

function Invoke-Step([string]$Name, [scriptblock]$Command) {
    Write-Host "==> $Name" -ForegroundColor Cyan
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE."
    }
}

try {
    if ($RequireDocker) {
        $env:PERSONA_REQUIRE_DOCKER_TESTS = 'true'
    }

    Invoke-Step 'Restore local tools' { dotnet tool restore }
    Invoke-Step 'Restore packages' { dotnet restore Persona.slnx }
    if (-not $SkipFormat) {
        Invoke-Step 'Verify formatting' { dotnet format Persona.slnx --verify-no-changes --no-restore }
    }
    Invoke-Step 'Build (warnings as errors)' { dotnet build Persona.slnx --no-restore --configuration $Configuration -warnaserror }
    Invoke-Step 'Run tests' { dotnet test Persona.slnx --no-build --configuration $Configuration }
    Invoke-Step 'Verify EF Core model matches migrations' {
        dotnet ef migrations has-pending-model-changes `
            --project src/Persona.Infrastructure `
            --startup-project src/Persona.Infrastructure `
            --configuration $Configuration `
            --no-build
    }

    Write-Host 'Validation succeeded.' -ForegroundColor Green
}
finally {
    Pop-Location
}
