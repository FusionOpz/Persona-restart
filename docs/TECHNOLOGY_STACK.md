# Persona Technology Stack

**Status:** Revised engineering baseline for Copilot Code (KoboldCpp-first)  
**Companion:** `docs/PROJECT_CHARTER.md`  
**Target location:** `docs/TECHNOLOGY_STACK.md`

## 1. Architecture Decision

Build Persona as a **modular monolith** in **C# / .NET 10**, with an **ASP.NET Core Blazor Web App** frontend, a PostgreSQL database, and separate durable background workers for AI imagery and other long-running operations. Use **KoboldCpp as the preferred local engine for both language and image inference**, while integrating through provider interfaces, not hard-coded SDK calls in UI or domain logic. Create a new solution from zero; historical code is not a baseline.

This stack is a **recommended target**, not a claim that every dependency is already installed or implemented.

## 2. Recommended Stack

| Layer | Selection | Status / reason |
|---|---|---|
| Language and runtime | C# / .NET 10 | Pin the new SDK with `global.json` |
| Web/backend | ASP.NET Core | Application host, APIs, authentication, orchestration |
| UI | Blazor Web App, interactive server rendering initially | New clean-slate Blazor UI; responsive character-first UX |
| Live updates | Blazor interactivity; SignalR or SSE for dedicated generation streams | Avoid polling for chat tokens/job status; choose per transport |
| Persistence | PostgreSQL + EF Core 10 + Npgsql provider | Transactional application data and migrations |
| Semantic memory | pgvector extension in PostgreSQL | Vector search alongside relational memory; optional until P5 |
| Text inference | `IChatInferenceProvider`; **KoboldCpp** primary adapter | GGUF local language models; chat/streaming; hosted adapters optional |
| Embeddings | `IEmbeddingProvider`; **KoboldCpp if compatible with chosen embedding model/API** | Validate output, dimensionality and retrieval quality in P0; separate provider only if needed |
| Image inference | `IImageGenerationProvider`; **KoboldCpp primary adapter** | Bundled stable-diffusion.cpp; text-to-image, image-to-image, edits; ComfyUI optional fallback for unmet workflows |
| Media storage | `IAssetStore`; local filesystem development, S3-compatible object storage deployment | Store binaries outside database; metadata in PostgreSQL |
| Job processing | PostgreSQL-backed durable job/outbox + .NET `BackgroundService` worker | Recoverable jobs; avoid in-memory-only queues |
| Authentication | ASP.NET Core Identity, cookie-based web auth initially | User ownership and role checks; external auth optional |
| Configuration/secrets | ASP.NET Core options, user secrets in dev, environment/secret store in deployment | Never commit keys |
| Telemetry | `ILogger`, OpenTelemetry traces/metrics, health checks | Trace inference/job failures without exposing private messages |
| Tests | xUnit, ASP.NET Core integration tests, PostgreSQL integration environment | Unit, persistence, authorization, API and end-to-end checks |
| Deployment | Docker Compose initially; Linux containers, reverse proxy/TLS | Local development and single-host deployment first |
| CI | GitHub Actions (`.github/workflows/ci.yml`) | Restore, format, build, tests, migration validation, container checks |

### External documentation supporting compatibility and feasibility

- Microsoft describes Blazor as a .NET web UI framework with server-side rendering and interactive components: https://learn.microsoft.com/en-us/aspnet/core/blazor/hosting-models?view=aspnetcore-10.0
- Microsoft lists `Npgsql.EntityFrameworkCore.PostgreSQL` among EF Core providers and cautions about matching major versions: https://learn.microsoft.com/en-us/ef/core/providers/
- KoboldCpp documents image generation via bundled stable-diffusion.cpp, plus A1111/Forge, OpenAI image and ComfyUI-compatible endpoints: https://koboldcpp.net/docs/features/image-generation/
- KoboldCpp project and text-generation capabilities: https://github.com/LostRuins/koboldcpp
- ComfyUI is a **fallback**, not a required primary service: https://docs.comfy.org/tutorials/basic/image-to-image
- pgvector documents vector similarity search in PostgreSQL: https://github.com/pgvector/pgvector

## 3. AI and Visual Processing

### Text generation

Contract: `IChatInferenceProvider` uses a KoboldCpp adapter (prefer a documented compatible chat/completion API) and supports streamed tokens, cancellation, model configuration, request correlation, structured tool/decision output when supported, and explicit errors. Build prompts from stable character definition + active user persona + scene state + recent messages + retrieved authorized memories. Do not allow model text to directly change durable character identity or permissions.

### Avatar generation

`IAvatarService` composes appearance constraints and references, calls the KoboldCpp-backed `IImageGenerationProvider`, saves candidate assets and provenance, and supports selecting a canonical version. Canonical selection is an explicit transaction; keep older versions and references. Avatar generation and conversational scenes use shared inference/storage contracts, but separate business workflows.

### Automatic scene imagery

`ISceneVisualTrigger` evaluates message/scene events using configurable frequency, cooldown, deduplication and budget policy. It creates a durable `ImageGenerationJob` linked to the exact conversation, scene revision, character references and prompt version. Worker claims the job, invokes the provider, validates output, persists the asset, then publishes completion/failure status. Chat never waits on the image job. A character can suggest a visual event, but the server policy decides whether to schedule it.

### Visual continuity

Store canonical avatar ID, appearance profile revision, references, scene-specific clothing/state and preferred style. Pass those references to image-capable workflows. Track seeds, workflow/model IDs, prompts and reference IDs where permissible. Treat likeness consistency as a measured quality target, not a guarantee.

### Memory

Store message history relationally. Extract candidate long-term memories with provenance and scopes (`owner`, `user persona`, `character`, `world`, `conversation`). Use pgvector for authorized retrieval once needed. Version embedding models and support reindexing. Separate proposed personality changes from accepted character definition changes.


### KoboldCpp integration contract and security

KoboldCpp **does support image generation**, not just text. Its official documentation describes bundled `stable-diffusion.cpp`, running image and text models together or separately, and image endpoints including `POST /sdapi/v1/txt2img`, `POST /sdapi/v1/img2img`, `POST /v1/images/generations`, and `POST /v1/images/edits`. The adapter should prefer one tested API surface and isolate endpoint-specific payloads behind `IImageGenerationProvider`. Image-to-image provides a path for avatar-based visual references, but **consistent character identity must be benchmarked** against chosen models; endpoint availability does not guarantee high-quality likeness preservation.

**Critical security warning:** KoboldCpp's image documentation states that `--password` **does not protect image endpoints**. Never expose the KoboldCpp listener directly to untrusted networks. Bind to localhost or a private container network, apply network-level access restrictions, and route all image generation through Persona's authenticated server-side API with per-user quotas and authorization. Verify behavior against the exact deployed KoboldCpp version.

**Resource policy:** When sharing one GPU between text and image models, implement per-provider concurrency limits and backpressure. If image jobs cause chat latency or out-of-memory failures, support separate KoboldCpp processes/hosts for text and images while keeping one provider family. Test memory use on the actual deployment GPU.

**Fallback criteria:** Add ComfyUI only if required reference conditioning, multi-character consistency, advanced editing or model compatibility cannot be delivered satisfactorily through the selected KoboldCpp image model. No fallback should be silently activated without configuration.

## 4. Suggested Solution Boundaries

Create the following projects as the initial new solution boundaries:

- `Persona.Domain`: entities, value objects, domain rules; no provider SDK dependencies.
- `Persona.Application`: use cases, orchestration, service interfaces, policies.
- `Persona.Infrastructure`: EF Core, PostgreSQL, storage, inference adapters, jobs.
- `Persona.Web`: Blazor components, endpoints, auth integration, streaming UI.
- `Persona.Worker` (**add only when justified**): durable generation worker process; initially hosted service may suffice.
- `Persona.Tests` and `Persona.IntegrationTests`: focused unit and integration coverage.

Do **not** create a separate .NET assembly for every logical subsystem. Organize by feature folders and split only when independent deployment or dependency isolation warrants it.

## 5. Data Model Targets

- `Users`, `UserPersonas`
- `Characters`, `CharacterDefinitions`, `CharacterAppearanceRevisions`
- `AvatarAssets`, `AvatarGenerationRequests`
- `Conversations`, `ConversationParticipants`, `Messages`, `MessageRevisions`
- `Worlds`, `Scenes`, `SceneParticipants`, `SceneStateRevisions`
- `Memories`, `MemorySources`, `MemoryEmbeddings`
- `PersonalityChangeProposals`, `RelationshipStates`
- `VisualAssets`, `SceneImageRequests`, `GenerationJobs`
- `ProviderConfigurations` (secrets stored separately), `AuditEvents`

Names are conceptual. Before adding tables, design these concepts for the new schema and use reversible, tested EF Core migrations.

## 6. Deployment Topology

**Development:** Persona.Web + PostgreSQL + local asset directory + KoboldCpp (text and image models configured). ComfyUI is optional only when a tested workflow cannot be delivered by KoboldCpp. Start only required services. Local inference can run on host GPU while the web stack runs in containers.

**Initial deployment:** reverse proxy with HTTPS -> Persona.Web; private PostgreSQL; durable worker; private asset storage; configured inference endpoints. Only web ingress is publicly exposed. Enforce owner authorization on every media URL and memory query.

**Scale later:** move worker into separate process, add object storage and queue infrastructure when measured load justifies them. Do not introduce Kubernetes, Redis, or microservices by default.

## 7. Operational and Security Requirements

- Authorization on characters, conversations, assets, memories, jobs and world membership.
- Strict upload type/size validation, media scanning policy, safe file names and access-controlled downloads.
- Timeout, cancellation, bounded concurrency, idempotency keys, retries with backoff, dead-letter state, and job recovery after restart.
- Resource budgets for image generation; auto-generation on/off and frequency per user/conversation.
- Moderation and reporting before public character discovery/sharing.
- Data retention, export and deletion paths, including images, embeddings and derived memory.
- Avoid logging raw prompts/messages by default; redact secrets and sensitive payloads.
- Backups and restore drills for PostgreSQL and assets; migrations applied deliberately.

## 8. Explicitly Deferred or Optional

- Dedicated vector database: **defer**; start with PostgreSQL/pgvector.
- Redis and distributed queue: **defer** until job throughput requires them.
- Kubernetes: **defer**.
- Native mobile apps: **defer**; responsive web first.
- Custom foundation-model training: **out of initial scope**.
- Specific image checkpoints and hosted model vendors: **unselected** pending licensing, hardware and quality tests.
- ComfyUI: **optional fallback**, only if KoboldCpp cannot meet visual consistency, reference-conditioning, or editing requirements.
- Paid cloud services: **optional**; no mandatory vendor lock-in.

## 9. P0 Verification Checklist for Copilot Code

1. Create the new `.slnx`, project references, package versions, `global.json`, minimal UI and tests.
2. Establish a new baseline with no assumed implemented authentication, chat, memory, avatar or image features.
3. Verify selected .NET/EF/Npgsql version compatibility and record pinned versions.
4. Verify KoboldCpp version, text chat/streaming endpoints, image model loading, `/sdapi/v1/txt2img` and `/sdapi/v1/img2img` behavior, and image editing/reference support using real test requests. Do not assume the selected models are installed. Check optional fallback providers only if needed.
5. Design durable job persistence for the new schema (ADR-0004); add a separate worker process only for a demonstrated gap.
6. Produce ADRs for provider abstraction, image jobs, asset storage and memory scoping.
7. Run new solution restore/build/tests and record exact results; do not claim checks not executed.
8. Propose a minimal first vertical slice: create character -> generate/select avatar -> chat -> trigger image -> reload persistent state.

## 10. Engineering Workflow

For each increment: define acceptance criteria, implement integrated changes, add tests and migrations, run formatting/build/tests, update documentation/changelog/roadmap, list changed files, report verification and untested environments, and suggest a Git commit message. Do not silently replace the architecture established by the ADRs in `docs/adr/`, or advance milestones before their exit criteria pass.

**Suggested commit:** `docs: standardize Persona inference on KoboldCpp for text and images`

**Decision status:** KoboldCpp is the preferred inference engine for text **and** images; model selection and quality validation remain open. This document proposes implementation choices consistent with the charter. The new clean-slate implementation and its tests establish actual status; specific model choices, hosting providers, and additional infrastructure remain open until tested.
