# Persona Phased Milestone Plan

**Status:** Active. P0 is in progress; see the acceptance checklist below.
**Companions:** `docs/PROJECT_CHARTER.md`, `docs/PROJECT_OUTLINE_AND_REQUIREMENTS.md`, `docs/TECHNOLOGY_STACK.md`, `docs/adr/`

Phases express dependency order, not dates. A phase is complete only when its exit tests pass. No phase starts
before the previous exit gate passes, unless a documented decision says otherwise.

## Phase overview

| Phase | Goal | Key requirements | Exit gate | Status |
|---|---|---|---|---|
| **P0** | Clean-slate foundation and infrastructure validation | FR-10.1 (config), FR-10.4 (optional Ollama), NFR-01, NFR-05, NFR-07, NFR-08 | Runnable host; reproducible build/tests; migration strategy; ADRs; documented provider checks | **Code and automated checks pass. One environment item is open (repeatable KoboldCpp image generation); see below.** |
| P1 | Character creation and Avatar Studio | FR-01.1–.2 (foundation), FR-03, FR-04, FR-10.3, AT-01–03, AT-15 | Generate/select an avatar, restart, reopen the same canonical identity | Not started |
| P2 | Persistent streaming conversations and user personas | FR-02, FR-05, FR-10.2, AT-04, AT-05, AT-08 | Resume a thread after restart with the correct character and persona | Not started |
| P3 | Automatic conversational images | FR-06, AT-06, AT-07, AT-09, AT-16 | A scene event yields one image without blocking chat; routine chat does not flood | Not started |
| P4 | Visual continuity | FR-04.4, FR-06.4, FR-06.9 | Correct references are used; the canonical avatar is never overwritten | Not started |
| P5 | Memory and personality development | FR-07, FR-02.4, AT-10, AT-11 | Scoped recall without leaks; auditable, reversible changes | Not started |
| P6 | Multi-character conversations and worlds | FR-08, AT-12 | Only active characters speak, with correct attribution | Not started |
| P7 | Bounded autonomy and relationships | FR-06.8, FR-07.7, FR-08.6 | Autonomous events obey settings, budgets and approvals | Not started |
| P8 | Discovery and community | FR-09 | Public/private access and moderation validated before public release | Not started |

## P0 acceptance checklist

Verified 2027-01-01 on the primary Windows 11 workstation. See the CHANGELOG for exact commands.

| # | Criterion | Evidence | Status |
|---|---|---|---|
| P0-1 | New solution from zero; no old code or data imported | Repository held only docs at `a76fcaa`; new `Persona.slnx` with 6 projects (ADR-0001) | ✅ Passed |
| P0-2 | Consistent build settings: nullable, analyzers, formatting, central packages, SDK pin | `Directory.Build.props`, `.editorconfig`, `Directory.Packages.props`, `global.json` (ADR-0007) | ✅ Passed |
| P0-3 | Reproducible restore/format/build/test | `scripts/validate.ps1` and CI workflow; local run passed | ✅ Passed locally. CI not yet run on GitHub. |
| P0-4 | Minimal runnable web app with status page and health endpoints | `/`, `/health`, `/health/ready`; ran against migrated PostgreSQL and live KoboldCpp | ✅ Passed |
| P0-5 | Provider contracts at the application boundary; separate KoboldCpp and Ollama configuration; no full inference | `Persona.Application/Inference`; `Inference:KoboldCpp`, `Inference:Ollama`, `Inference:Routing` (ADR-0002) | ✅ Passed |
| P0-6 | Persona runs with Ollama disabled (AT-14, first half) | Default configuration; integration tests run with Ollama disabled | ✅ Passed |
| P0-7 | PostgreSQL/EF Core infrastructure and migration strategy | Baseline migration; Testcontainers tests; `dotnet ef database update` against compose PostgreSQL (ADR-0003) | ✅ Passed |
| P0-8 | Starter tests for the foundation | 42 unit + 9 integration tests pass; 2 opt-in live tests | ✅ Passed |
| P0-9 | ADRs, milestone plan, changelog; clean-slate wording reconciled | `docs/adr/`, this file, `CHANGELOG.md`, charter/stack/outline amendments | ✅ Passed |
| P0-10 | KoboldCpp text: reachable, model loaded, chat and streaming work | `scripts/Test-KoboldCpp.ps1 -IncludeGeneration`: KoboldCpp 1.126.2; non-streaming and SSE streaming chat succeeded | ✅ Passed (with a reasoning-model finding, ADR-0002) |
| P0-11 | KoboldCpp images: text-to-image and reference-conditioned generation produce images, repeatably | Run 1: empty images (`total_img_gens=0`; the image model could not run while the 27B text model was loaded). Run 2, after a KoboldCpp reconfiguration by the user: **txt2img succeeded** (256×256, 8 steps, about 7.1 s, valid PNG). `/sdapi/v1/img2img` returned empty images for every payload variant, but **`/v1/images/edits` (multipart, reference image) succeeded** (about 7.7 s, valid PNG). After that, every image request (txt2img included) returned empty output in under 1 s with `total_img_gens` stuck at 4. Cause unknown; the KoboldCpp console is needed. | ⚠️ **Partial: each path worked at least once, not yet repeatable** |
| P0-12 | Optional Ollama connectivity tested separately | Live probe: Ollama 0.40.26 reachable from Windows, 1 model installed | ✅ Passed (reachability only; chat/embeddings not exercised) |

### Remaining before P1 may start

1. **P0-11:** make KoboldCpp image generation **repeatable** on the target GPU. Check the KoboldCpp console for
   the error behind the empty outputs that followed the first `/v1/images/edits` call, then re-run
   `pwsh ./scripts/Test-KoboldCpp.ps1 -IncludeGeneration` until `txt2img` and `Reference generation` both pass on
   at least three consecutive runs. If VRAM contention is the cause, options in order of simplicity are: a smaller
   text model; `--sdoffloadcpu`, `--sdvramlimit` or `--sdvaeauto`; or a separate KoboldCpp instance for images.
   Record the working configuration, VRAM use and latency. Also note that MOSS-Image currently works for reference
   edits only through `/v1/images/edits`, not `/sdapi/v1/img2img` (ADR-0002).
2. **P0-3:** push the branch and confirm the GitHub Actions workflow passes on a .NET 10 SDK.
3. Record the decisions that depend on the P0-11 result: whether text and images share one KoboldCpp instance,
   and the image model/licence candidate for P1.

### Open decisions carried forward (not P0 blockers)

- Embedding provider (KoboldCpp reported `embeddings=false`): decide before P5 (ADR-0006).
- Whether Persona.Web runs directly on Windows or in Docker. P0 assumes Windows, so provider URLs use `127.0.0.1`.
- Authentication model details (ASP.NET Core Identity) are scheduled at the start of P1, because ownership
  (FR-01.2) is required for characters and media.

## Requirement traceability (P0)

| Requirement | P0 coverage |
|---|---|
| FR-10.1 | Providers configured with enabled state, base URL and timeout. The named-provider registry UI is deferred. |
| FR-10.4 | Ollama optional and disabled by default; app starts without it (tests). |
| FR-10.5 | Per-operation routing options with startup validation. |
| FR-10.6 | No implicit fallback; unroutable configuration fails at startup. |
| FR-10.8 | Read-only provider diagnostics on the status page (partial). |
| NFR-01 | Config-only endpoints, URL validation, no redirects or proxies, no secrets in source. |
| NFR-05 | Windows host development, container-ready PostgreSQL, no Docker needed for KoboldCpp. |
| NFR-07 | Liveness/readiness endpoints; safe error descriptions; provider details only in server logs. |
| NFR-08 | Versioned migrations; pending migrations block readiness. |

## Next bounded task (after P0 exit)

**P1.1: Accounts and character definition CRUD** (FR-01.1, FR-01.2, FR-03.1–FR-03.3, AT-01): ASP.NET Core
Identity cookie auth, the `Character` and `CharacterDefinitionRevision` entities with migrations, owner-scoped
repository and authorization, a Character Editor page with preview, and tests for persistence, validation and
cross-account denial. Avatar Studio (P1.2) follows once jobs and asset storage (ADR-0004/0005) are implemented.
