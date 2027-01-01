# Persona: Complete Project Outline and Requirements

**Status:** Proposed consolidated implementation specification  
**Audience:** Matthew and Copilot Code  
**Repository destination:** `docs/PROJECT_OUTLINE_AND_REQUIREMENTS.md`  
**Companions:** `docs/PROJECT_CHARTER.md`, `docs/TECHNOLOGY_STACK.md`  
**Baseline principle:** Start from a clean source tree. Prior Persona code and data are historical references only; retain Git history where applicable.

## 1. Product Definition

Persona is an original, character-first conversational AI platform inspired by the fundamental character-creation and chat experience of Chai AI, not a reproduction of its proprietary UI or assets. Users create AI characters, assign visual identities, converse through selectable user personas, return to persistent histories, and participate in shared scenes/worlds. The system can generate relevant conversational images automatically. Characters have stable identities, scoped memories, relationships, and controlled opportunities to develop through experience.

### Goals

- Natural, expressive, distinctive characters rather than generic assistants.
- Character creation with a first-class **AI avatar generator**.
- **Automatic** and on-demand conversation images, linked to actual scene state.
- Persistent, privacy-scoped memories and inspectable personality development.
- Multiple user personas, multiple characters per scene, and reusable worlds.
- KoboldCpp running **natively on Windows** as the primary text **and** image engine.
- Optional **Ollama in WSL2** as a secondary text/embedding provider; no Ollama dependency for baseline operation.
- Original responsive web interface, secure multi-user foundation, and extensible provider contracts.

### Non-goals for first release

- Pixel-perfect cloning of Chai, copying branded assets or proprietary models.
- Training foundation models from scratch.
- Mandatory cloud AI subscriptions.
- Generating an image after every message.
- Unbounded autonomous character activity or unrestricted access to the host system.
- Native mobile apps, distributed microservices, or Kubernetes at launch.

## 2. Deployment and Development Environment

### Target developer workstation

- **Windows 11** primary development and KoboldCpp host.
- **KoboldCpp Windows executable** launched and managed outside Persona, with configured GGUF chat model and optional compatible image model.
- **WSL2 Linux** may run Ollama separately, primarily for alternate text models or embeddings.
- Existing **RTX 4070 Super**, Intel **Core i9-14900K**, **128 GB RAM** (user-reported workstation). Actual GPU memory allocation and throughput must be measured; never promise concurrent text/image performance without a benchmark.
- .NET 10 SDK, Visual Studio or VS Code, PostgreSQL, Git; Docker optional for database/web deployment.

### Runtime topology

1. Browser -> HTTPS -> `Persona.Web` (Blazor/ASP.NET Core).
2. Web -> application/domain services -> PostgreSQL + private asset store.
3. Web/worker -> provider router -> **Windows KoboldCpp** (primary).
4. Web/worker -> **WSL2 Ollama** (optional fallback/secondary text and embeddings).
5. Background worker -> durable jobs -> image provider -> asset store -> conversation update.

**Do not expose inference servers directly to the internet.** Persona is the authenticated, rate-limited gateway. KoboldCpp's image endpoints are not protected by its `--password` option according to its documentation, so use localhost/private networking and host firewall restrictions. The public web app must never pass arbitrary user-supplied inference URLs directly to an HTTP client.

### Networking expectations

- Default KoboldCpp URL when Persona runs on **Windows host**: `http://127.0.0.1:5001` (configurable).
- Default Ollama URL when Windows can reach a **WSL2** service via localhost forwarding: `http://127.0.0.1:11434` (configurable and must be verified).
- In WSL NAT mode, Windows-to-WSL localhost access is documented, but if it fails, discover the distro IP with `wsl.exe hostname -I` and check Ollama binding/firewall; do not hard-code transient WSL IPs.
- With WSL mirrored networking, localhost can work in both directions. Never assume container `localhost` equals the Windows host. For containers, configure explicit host-reachable addresses and verify them in P0.
- KoboldCpp and Ollama can use separate endpoints simultaneously; Persona selects providers by task and configuration, not by port guessing.

## 3. Technology Stack

| Concern | Chosen or proposed technology |
|---|---|
| Language | C# / .NET 10 |
| Web | ASP.NET Core Blazor Web App, interactive server rendering initially |
| Data | PostgreSQL, EF Core 10, Npgsql |
| Semantic retrieval | PostgreSQL pgvector, added when memory retrieval requires it |
| Primary chat | KoboldCpp on Windows, OpenAI-compatible chat API or native Kobold API |
| Primary images | KoboldCpp on Windows, A1111-compatible image endpoints |
| Secondary chat | Ollama in WSL2, optional adapter |
| Embeddings | Provider abstraction; validate KoboldCpp embeddings or use optional Ollama |
| Durable jobs | PostgreSQL job/outbox table and .NET BackgroundService |
| Asset storage | Local private filesystem initially; S3-compatible object storage optional |
| Authentication | ASP.NET Core Identity and server-side authorization |
| Observability | ILogger, health checks, OpenTelemetry as warranted |
| Testing | xUnit, integration tests against PostgreSQL and mocked/real providers |
| Deployment | Windows development; Docker-compatible ASP.NET Core and database |

Provider and model selection must be configurable per operation. Image inference remains KoboldCpp-first; introduce ComfyUI only if tested image/reference workflows cannot satisfy visual continuity requirements.

## 4. Functional Requirements

Requirement IDs are stable references for issues, tests and milestones. **MUST** means required for the target product; phases determine implementation order. **SHOULD** is a strong recommendation. **MAY** is optional.

### FR-01 Accounts, ownership, settings

- **FR-01.1 MUST:** Register/sign in and manage account settings; support private development mode until auth is implemented.
- **FR-01.2 MUST:** Enforce ownership/visibility on characters, conversations, media, memories and jobs at the server.
- **FR-01.3 MUST:** Support account export and deletion with clear retention behavior.
- **FR-01.4 MUST:** Store user-specific model, image-frequency and privacy preferences.
- **FR-01.5 SHOULD:** Support user-visible AI provider availability and error status.

### FR-02 User personas

- **FR-02.1 MUST:** Create, edit, select, archive and delete multiple user personas.
- **FR-02.2 MUST:** Persona fields include name, description, optional avatar, background and preferences.
- **FR-02.3 MUST:** A conversation binds to an explicit user persona and records changes.
- **FR-02.4 MUST:** Prevent cross-persona memory leakage unless user explicitly enables sharing.

### FR-03 Character authoring

- **FR-03.1 MUST:** Create/edit/archive characters with name, summary, backstory, greeting, traits, behavior rules, example dialogue and tags.
- **FR-03.2 MUST:** Separate stable character definition from evolving memory and scene state.
- **FR-03.3 MUST:** Preview a character before saving or sharing.
- **FR-03.4 MUST:** Support private/public visibility with authorization; public publication deferred until moderation exists.
- **FR-03.5 SHOULD:** Maintain version history for material character-definition edits.

### FR-04 Avatar generator

- **FR-04.1 MUST:** Generate avatar candidates from structured appearance controls and natural-language descriptions.
- **FR-04.2 MUST:** Upload reference images, validate media and generate variations/refinements.
- **FR-04.3 MUST:** Select one canonical avatar; retain provenance and earlier revisions.
- **FR-04.4 MUST:** Track canonical appearance attributes, art style, outfit variants and scene-specific appearance changes.
- **FR-04.5 MUST:** Preserve character history when an avatar is regenerated or replaced.
- **FR-04.6 SHOULD:** Offer multiple candidates, progress, retry, cancel and explicit user selection.
- **FR-04.7 MUST:** Route image requests through server authorization and durable job processing.

### FR-05 Conversations

- **FR-05.1 MUST:** Start, list, resume, rename, archive and delete conversation threads.
- **FR-05.2 MUST:** Stream generated text and preserve message/speaker attribution.
- **FR-05.3 MUST:** Persist user and character messages, timestamps and revision metadata.
- **FR-05.4 MUST:** Support retry/regenerate and editing with traceable message revisions.
- **FR-05.5 MUST:** Use character definition, user persona, recent messages, scene and authorized memory in prompt assembly.
- **FR-05.6 MUST:** Handle model unavailability, cancellation and partial streams without corrupting history.
- **FR-05.7 SHOULD:** Support branches/forks, export and search within conversations.

### FR-06 Automatic conversational images

- **FR-06.1 MUST:** Detect scene-worthy events: location change, new character, major action or visually important moment.
- **FR-06.2 MUST:** Generate images without explicit user request when automatic mode is enabled.
- **FR-06.3 MUST:** Avoid image spam through cooldowns, deduplication, event scoring and budgets.
- **FR-06.4 MUST:** Compose image prompts from current scene, active cast, canonical visual identities and appearance state.
- **FR-06.5 MUST:** Persist queued/running/succeeded/failed/cancelled jobs and link images to scene/message revisions.
- **FR-06.6 MUST:** Keep text chat responsive while images are processing; show status and attach completed images in place.
- **FR-06.7 MUST:** Allow user to disable automation, adjust frequency, request an image, retry or cancel.
- **FR-06.8 SHOULD:** Permit characters to suggest visual moments; the server policy authorizes actual generation.
- **FR-06.9 MUST:** Treat visual continuity as a quality target with reference inputs and measurable tests, not a guarantee.

### FR-07 Memory and development

- **FR-07.1 MUST:** Persist episodic history separately from extracted semantic memories.
- **FR-07.2 MUST:** Attribute each memory to its source and scope (user, user persona, character, conversation/world).
- **FR-07.3 MUST:** Retrieve relevant authorized memories within a token budget.
- **FR-07.4 MUST:** Let users inspect, correct, pin and delete stored memories.
- **FR-07.5 MUST:** Keep personality-change proposals distinct from canonical character identity.
- **FR-07.6 MUST:** Apply durable character changes only under a configurable, auditable approval policy; support rollback.
- **FR-07.7 SHOULD:** Track relationships and familiarity as separate, scoped records.

### FR-08 Multi-character scenes and worlds

- **FR-08.1 MUST:** Support multiple characters in a conversation with independent prompts, voices and memories.
- **FR-08.2 MUST:** Track active, absent and exited participants; absent characters do not speak.
- **FR-08.3 MUST:** Support reusable worlds, locations and scene descriptions.
- **FR-08.4 MUST:** Route turns through an orchestrator with explicit speaker attribution.
- **FR-08.5 MUST:** Ensure images depict only scene participants and relevant world state.
- **FR-08.6 SHOULD:** Support relationship histories between characters with privacy-aware scope.

### FR-09 Discovery and community

- **FR-09.1 MUST (later phase):** Search/browse characters, filter by tags, favorite and view profiles.
- **FR-09.2 MUST (before public launch):** Creator attribution, publication controls, reporting and moderation workflows.
- **FR-09.3 SHOULD:** Support recommendations based on explicit preferences without exposing private chat data.

### FR-10 Inference management

- **FR-10.1 MUST:** Register named providers with type, base URL, model, capabilities, timeout and enabled state.
- **FR-10.2 MUST:** Implement KoboldCpp chat streaming, cancellation and error handling.
- **FR-10.3 MUST:** Implement KoboldCpp text-to-image and image-to-image with capability detection.
- **FR-10.4 MUST:** Implement optional Ollama chat adapter in WSL2; it must not be required to start Persona.
- **FR-10.5 MUST:** Provide per-task routing for chat, memory extraction, embeddings, avatar and scene image generation.
- **FR-10.6 MUST:** Never silently swap providers or models mid-conversation without recording it.
- **FR-10.7 MUST:** Bound GPU-intensive concurrent requests and surface backpressure clearly.
- **FR-10.8 SHOULD:** Provide provider diagnostics, latency/token metrics and a test connection action.

## 5. Nonfunctional Requirements

- **NFR-01 Security:** Enforce least privilege, secure cookies/CSRF protections, input validation, media validation, SSRF-safe provider configuration, secrets outside source control and HTTPS for remote access.
- **NFR-02 Privacy:** No cross-account/persona memory leakage. Retention, deletion and export include derived memories and images.
- **NFR-03 Reliability:** Jobs survive app restart; idempotent submission, bounded retries, lease expiration and failure recovery.
- **NFR-04 Responsiveness:** Streaming text begins without waiting for image completion; UI never locks during generation.
- **NFR-05 Portability:** Windows host development, optional WSL2 Ollama and container-ready web/database; do not require Docker for local KoboldCpp.
- **NFR-06 Accessibility:** Keyboard-operable controls, labels, responsive layout, contrast, image alt text where appropriate.
- **NFR-07 Observability:** Structured errors, request/job IDs, health checks and metrics; avoid storing raw private prompts in logs by default.
- **NFR-08 Data integrity:** Transactions, tested migrations, optimistic concurrency for edits and recoverable backups.
- **NFR-09 Resource control:** Configurable context length, generation quotas, image sizes, queue length, timeouts and per-provider concurrency.
- **NFR-10 Quality:** Reproducible character benchmark set for coherence, memory, visual continuity and multi-character attribution.
- **NFR-11 Licensing:** Track licenses for models, checkpoints, LoRAs, uploaded assets and libraries; review commercial-use permissions before public/commercial release.

## 6. Logical Architecture and Contracts

**Domain:** `Character`, `CharacterDefinitionRevision`, `UserPersona`, `Conversation`, `MessageRevision`, `World`, `Scene`, `Participant`, `Memory`, `PersonalityChangeProposal`, `VisualIdentity`, `Asset`, `GenerationJob`.

**Application services:** `ICharacterService`, `IConversationService`, `IUserPersonaService`, `IWorldService`, `IMemoryService`, `IAvatarService`, `ISceneImageService`, `IImageTriggerPolicy`, `IInferenceRouter`, `IJobScheduler`.

**Provider contracts:** `IChatInferenceProvider`, `IImageGenerationProvider`, `IEmbeddingProvider`, `IAssetStore`, `IProviderHealthCheck`.

**Infrastructure:** EF Core repositories/migrations, KoboldCpp adapters, optional Ollama adapters, PostgreSQL durable queue, asset store, structured diagnostics.

**UI:** Discover, Character Editor, Avatar Studio, Chat, World/Scene Editor, Memory Inspector, Provider Settings, Account/Privacy, Job Status.

**New solution:** Create `Persona.Domain`, `Persona.Application`, `Persona.Infrastructure`, `Persona.Web`, `Persona.Tests`, and `Persona.IntegrationTests`. Add `Persona.Worker` only if a separate process is warranted. Old source is not imported.

## 7. Data and Lifecycle Rules

1. All user-owned records have explicit owner/tenant scope and authorization checks.
2. Conversation message history is append/revision-oriented; edits do not silently rewrite source provenance.
3. Character identity, long-term memory, scene state, and relationships are distinct records.
4. Avatar and scene images store provider/model/workflow metadata, references, status, asset location and ownership.
5. Background job state: `Pending -> Leased/Running -> Succeeded | Failed | Cancelled`; expired leases recover safely.
6. Deletion policy covers original media, thumbnails, derived embeddings, memory summaries and cached references.
7. External model output is untrusted input; parse/validate before modifying durable state.
8. Prompt templates are versioned and testable; track which version produced each message or image.

## 8. Inference Integration Details

### KoboldCpp on Windows (primary)

- Default local base URL: `http://127.0.0.1:5001`.
- Chat: `POST /v1/chat/completions` with streaming when supported; native Kobold API remains an optional adapter for advanced sampling.
- Images: `POST /sdapi/v1/txt2img` and `POST /sdapi/v1/img2img` (validate selected model's capabilities).
- Diagnostics: use documented model/version/capability endpoints; don't assume image model is loaded merely because text works.
- Text and image can share a KoboldCpp process or use separate instances/ports if GPU contention requires it.
- Restrict network binding and host firewall access. **Do not rely on KoboldCpp's password to secure image endpoints.**

### Ollama in WSL2 (optional)

- Default candidate URL from Windows: `http://127.0.0.1:11434`; verify connectivity and WSL network mode.
- Chat: `POST /api/chat`; embeddings: `POST /api/embed` with an installed embedding model.
- Configurable adapter; only enabled when explicitly configured and health-checked.
- Provider router records chosen engine and model for each generation; fallback is opt-in and visible.
- Use separate model budgets; WSL2 and Windows GPU processes may contend for the same physical GPU.

### Example configuration schema (illustrative, not credentials)

```json
{
  "Inference": {
    "DefaultChatProvider": "kobold-windows",
    "DefaultImageProvider": "kobold-windows",
    "DefaultEmbeddingProvider": "kobold-windows",
    "Providers": [
      { "Name": "kobold-windows", "Type": "KoboldCpp", "BaseUrl": "http://127.0.0.1:5001", "Enabled": true },
      { "Name": "ollama-wsl2", "Type": "Ollama", "BaseUrl": "http://127.0.0.1:11434", "Enabled": false }
    ]
  },
  "Images": { "AutoGenerate": true, "Frequency": "Balanced", "MaxConcurrentJobs": 1 }
}
```

Configuration is a **design example**; exact .NET options shape must align with the new codebase. If the web app runs inside a container, replace `127.0.0.1` with explicitly reachable host addresses.

## 9. UI Outline

- **Home/Discover:** Recent chats, favorite characters, search, categories, create character.
- **Character Editor:** Definition, traits, greeting, examples, visibility, preview.
- **Avatar Studio:** Prompt and appearance controls, candidate gallery, reference upload, refine, select canonical, history.
- **Conversation:** Chat transcript, streaming messages, inline generated scene images, retry/edit, cast, active user persona, scene context.
- **Worlds:** World library, scene editor, cast participation and shared history.
- **Memory Inspector:** Per-character and per-user-persona memories, provenance, correction and deletion.
- **Settings:** Providers, generation quality/frequency, privacy, storage and diagnostics.
- **Admin (later):** Publication/moderation, job health and resource limits.

## 10. Phased Delivery and Exit Gates

### P0: Clean-slate foundation and infrastructure validation

- Create a new solution, projects, tests, configuration and documentation from zero; do not import old code or data.
- Verify .NET build/test baseline; connect Windows KoboldCpp for text and images; test optional WSL2 Ollama connectivity separately.
- Establish a requirement implementation matrix, new database migration strategy, initial ADRs and roadmap.
- **Exit:** Runnable new web host, reproducible build/tests, documented provider capability checks where available; no unverified claims.

### P1: Character creation and Avatar Studio

- Character CRUD, appearance profile, generation jobs, candidate selection and asset persistence.
- **Exit:** Generate/select an avatar, restart Persona, reopen the same canonical identity.

### P2: Conversational vertical slice

- Streaming chat, character prompting, selectable user personas, persistent threads, retry/edit.
- **Exit:** Reopen a thread after restart and continue with correct character/user persona.

### P3: Automatic scene images

- Scene trigger policy, durable image jobs, inline results, controls, failure recovery.
- **Exit:** Significant scene event yields an image without blocking text; routine chat avoids excessive images.

### P4: Visual continuity

- Reference image workflow, appearance revisions, scene state, identity-consistency evaluation.
- **Exit:** Images use correct references and do not overwrite canonical avatar/history.

### P5: Memory and personality development

- Semantic retrieval, scoped memories, provenance, editing/deletion, proposed personality changes.
- **Exit:** Character recalls allowed experiences; changes are auditable and reversible; no cross-scope leaks.

### P6: Multi-character conversations and worlds

- Cast participation, speaker routing, shared scene context, per-character memory.
- **Exit:** Multiple active characters respond coherently; absent characters remain silent.

### P7: Bounded autonomy and relationships

- Character-initiated moments, evolving relationships, user policy, budgets, audit trail.
- **Exit:** Autonomous events obey user settings, resource limits and approval policy.

### P8: Discovery/community

- Search, favorites, publication, creator profiles, moderation and reporting.
- **Exit:** Public/private access and moderation flows validated before public release.

## 11. Acceptance Test Matrix

| Test ID | Scenario | Pass condition |
|---|---|---|
| AT-01 | Create character | Saved definition reopens unchanged |
| AT-02 | Generate avatar | Candidates saved; canonical selection survives restart |
| AT-03 | Replace avatar | Older revisions and chat history retained |
| AT-04 | Stream conversation | Partial tokens appear; final message persists once |
| AT-05 | Resume chat | Correct user persona, character and history restored |
| AT-06 | Auto-image trigger | Major scene change queues one relevant image |
| AT-07 | No-image trigger | Ordinary dialogue does not flood generation queue |
| AT-08 | Provider offline | Useful error, no corrupted thread or lost job |
| AT-09 | Restart during image job | Lease recovery or terminal failure is deterministic |
| AT-10 | Memory isolation | User A/persona A cannot retrieve unauthorized memories |
| AT-11 | Personality evolution | Proposed changes reviewed, versioned and reversible |
| AT-12 | Multi-character scene | Only active characters speak with correct attribution |
| AT-13 | Windows KoboldCpp | Chat streaming and image endpoint work through Persona |
| AT-14 | WSL2 Ollama optional | With Ollama disabled, Persona still runs; when enabled, routing works |
| AT-15 | Media security | Unauthorized image access denied; upload validation enforced |
| AT-16 | Resource pressure | Bounded jobs and concurrency; chat remains responsive |

## 12. Copilot Code Working Agreement

1. Read this document, charter, technology stack and the **new clean source tree** before editing.
2. This is an **explicit clean-slate restart**. Do not import or migrate old Persona code or data; retain Git history as reference.
3. Choose one bounded requirement set and implement it end-to-end (domain, persistence, UI, DI, tests, docs).
4. Keep provider-specific HTTP payloads inside infrastructure adapters; never put them in Razor components.
5. Add integration tests with fake providers plus explicit opt-in live KoboldCpp/Ollama smoke tests.
6. Treat source-controlled sample configuration as non-secret; use user secrets/environment variables for credentials.
7. Validate build, tests, migrations and representative UI flows; distinguish executed tests from proposed checks.
8. For each package/change, list changed files, update changelog, roadmap and ADRs as applicable, and provide a Git commit message.
9. Review milestone exit criteria before advancing. No speculative claims of completed functionality.
10. Prefer explicit, comprehensible design and original Persona UX over speculative features or unnecessary new dependencies.

## 13. Open Decisions for P0

- Exact KoboldCpp version and selected chat/image models; verify image reference and editing quality on actual hardware.
- Whether text and images can share one KoboldCpp instance without unacceptable contention.
- Embedding provider: KoboldCpp vs optional Ollama; test embedding model availability and retrieval accuracy.
- Whether Persona.Web runs directly on Windows or in Docker; this determines provider URLs.
- New database/storage layout and initial migration design; no old database migration.
- Asset storage location, retention policy and deployment security model.
- Exact public sharing and moderation policies before community launch.

## 14. References

- KoboldCpp API overview: https://koboldcpp.net/docs/api/overview/
- KoboldCpp image generation: https://koboldcpp.net/docs/features/image-generation/
- KoboldCpp streaming: https://koboldcpp.net/docs/api/streaming/
- Ollama chat API: https://docs.ollama.com/api/chat
- WSL networking: https://learn.microsoft.com/en-us/windows/wsl/networking
- ASP.NET Core hosted services: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services?view=aspnetcore-10.0

**Suggested Git commit:** `docs: define complete Persona requirements and Windows KoboldCpp integration plan`
