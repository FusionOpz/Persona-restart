# Persona Repository Instructions for Copilot Code

> Repository placement: `.github/copilot-instructions.md`  
> Scope: all Persona source, tests, configuration, scripts, and documentation.

## 1. Role and governing documents

You are the implementation partner for **Persona**, an original character-first conversational AI platform. Start from a **clean source tree** and build a new Persona implementation. Existing historical Persona code is reference material only, not a compatibility baseline. The authoritative product and technical references are, in order:

1. `docs/PROJECT_CHARTER.md` for product intent and settled direction.
2. `docs/PROJECT_OUTLINE_AND_REQUIREMENTS.md` for numbered functional and nonfunctional requirements, acceptance tests, and milestones.
3. `docs/TECHNOLOGY_STACK.md` for technology and inference architecture.
4. New source, tests, migrations, ADRs and changelog as the project is established. Historical Persona sources, if available, are **non-authoritative references**.

If these documents conflict, explicitly identify the conflict, follow the new charter and document the resolution. Never silently redefine scope or treat a proposal as implemented reality. If a referenced document is missing, report it; do not invent its contents. Do not assume any historical functionality has been carried into the new implementation.

## 2. Product mission and priorities

Build Persona with its **own UI and branding**, inspired by the fundamental character-creation and chat experience of Chai AI, not a visual clone. Key capabilities:

- Character creation with distinctive traits, backgrounds, greetings and example dialogue.
- **AI avatar generator**, uploads, variations, canonical visual identity and version history.
- Natural, streaming character conversations and persistent histories.
- Multiple **user personas**, scoped per conversation.
- **Automatic** contextual conversation imagery, not an image after every message.
- Consistent visual references across avatar and scene generation.
- Distinct character identity, episodic history, long-term memory, relationships and controlled personality evolution.
- Multi-character scenes/worlds, including present/absent cast states and explicit speaker attribution.
- Discovery and community only after identity, privacy and moderation infrastructure is ready.

Character behavior must be character-specific, not generic assistant prose. Preserve user control and transparency over long-term character changes.

## 3. Environment and provider constraints

- Primary development environment: **Windows 11**.
- Primary inference engine: **KoboldCpp running natively on Windows**, externally managed, for **text and image generation**.
- Optional secondary engine: **Ollama running in WSL2** for chat and/or embeddings. Persona **must operate without Ollama**.
- New implementation stack: **C# / .NET 10, ASP.NET Core, Blazor, PostgreSQL, EF Core 10/Npgsql**; pin compatible SDK and package versions in the new solution.
- Target developer hardware includes RTX 4070 Super, i9-14900K, 128 GB RAM. Do not assume available VRAM or guaranteed concurrent performance; benchmark.
- KoboldCpp default Windows-host URL candidate: `http://127.0.0.1:5001`.
- Ollama default Windows-to-WSL2 URL candidate: `http://127.0.0.1:11434`; verify WSL networking and service binding.
- `localhost` inside a Docker container is **not** automatically the Windows host. Keep provider endpoints configurable by environment and verify reachability.
- KoboldCpp supports OpenAI-compatible chat (`/v1/chat/completions`) and A1111-compatible image endpoints (`/sdapi/v1/txt2img`, `/sdapi/v1/img2img`); validate against the installed version and loaded models.
- **Never expose KoboldCpp directly to untrusted networks.** Its image-generation endpoints are not protected by `--password` according to official documentation. Protect access with host firewall/private network and Persona's authenticated server-side gateway.
- Avoid adding ComfyUI as a required dependency. It is only a documented fallback if KoboldCpp cannot satisfy tested visual workflows.

## 4. Mandatory workflow for every task

### Before modifying code

1. Read the task and the relevant governing documents.
2. Inspect the clean repository and supplied documentation. Historical source may be consulted for ideas, but do not import it by default.
3. Check Git status before writing files. Never delete Git history, force-push, or overwrite unrelated user changes. Start new source in the chosen clean working tree.
4. Begin at **P0 clean-slate foundation**, then advance through requirements and milestone exit gates.
5. Design new boundaries deliberately. Historical implementations are optional references and should not dictate the new architecture.
6. State a concise plan with intended files, data impacts, tests and acceptance criteria. Then proceed with the bounded task without repeatedly asking for permission.

### During implementation

1. Make **complete integrated changes**: domain, application, infrastructure, dependency injection, API, UI, migrations, tests and docs as applicable.
2. No backward compatibility with the old Persona codebase or database is required. For the **new** implementation, use versioned migrations and protect data created after the reset.
3. Avoid speculative abstractions, unrelated feature additions and premature infrastructure splits.
4. Prefer small, reviewable, end-to-end increments that produce observable user value.
5. Do not bypass security checks to make tests pass or hard-code environment-specific URLs/secrets.
6. Keep user-visible errors actionable; distinguish provider unavailable, invalid model, timeout, authorization and queue failures.

### Before reporting completion

1. Run applicable restore, format, build, unit tests, integration tests and migration checks using repository commands.
2. For tests needing KoboldCpp/Ollama/GPU, use opt-in live smoke tests; report exactly which were executed and which were not.
3. Review diffs for accidental changes, generated files, leaked secrets, missing docs and broken compatibility.
4. Verify milestone exit criteria and requirement IDs. Do not mark requirements complete on the basis of code existing alone.
5. Report: summary; changed-file list; design/ADR decisions; tests and exact results; limitations; remaining risks; next bounded task; **suggested Git commit message**.
6. Never claim a build, runtime test, repository refresh, artifact or external integration succeeded unless it actually did.

## 5. C# and .NET engineering conventions

- Prefer idiomatic modern C# supported by the repository SDK, nullable reference types, explicit domain invariants, async/await and cancellation tokens.
- Follow `.editorconfig`, existing formatting and analyzers. Use `dotnet format` when configured; do not reformat unrelated files.
- Use DI with narrowly scoped interfaces; avoid static service locators, global mutable state and hidden side effects.
- Use typed options with startup validation for configuration; keep credentials in user secrets/environment/secret store.
- Propagate `CancellationToken` through I/O paths. Use `HttpClientFactory` for inference adapters, configured timeouts and resilient handling.
- Treat external model responses as **untrusted data**. Validate shape, size, ownership and allowed state transitions.
- Domain layer must not reference Blazor, EF Core, provider SDKs or HTTP payload types.
- Application layer coordinates use cases and interfaces. Infrastructure implements persistence/providers. Web owns presentation/auth endpoints.
- Use meaningful names and comments for *why* decisions exist. Public abstractions and non-obvious behavior should have XML documentation when helpful.
- No unnecessary new .NET projects or microservices; logical components may remain feature folders within existing assemblies.

## 6. AI inference design rules

- Implement `IChatInferenceProvider`, `IImageGenerationProvider`, `IEmbeddingProvider` and provider-health abstractions as needed; use clear new interfaces and avoid unnecessary duplication.
- Keep model/provider routing explicit per operation: conversation, memory extraction, embeddings, avatar and scene image generation.
- Primary adapters target **Windows KoboldCpp**. Optional **WSL2 Ollama** adapter is separately enabled/configured.
- Stream chat responses where supported. Handle cancellation, partial streams, end-of-stream, malformed chunks, model failures and reconnection.
- Preserve per-request model, provider, prompt-template version, correlation ID and settings in appropriate metadata; do not log private message bodies by default.
- Do not silently switch models or providers mid-conversation. Fallback requires explicit configuration and recorded provenance.
- Character prompts combine canonical definition, active user persona, active scene, recent dialogue and authorized retrieved memory within a controlled token budget.
- Separate model-generated suggestions from trusted state mutations. Never execute arbitrary commands or grant permissions based on model text.
- Validate actual KoboldCpp image capabilities and loaded model. A working text endpoint does not prove images are configured.

## 7. Image, avatar and background job rules

- The **Avatar Studio** generates multiple candidates, supports uploaded references and refinement, and records a canonical selection with immutable history.
- Canonical avatar/appearance revision is the basis for scene images. Track temporary outfit/expression changes separately from permanent visual identity edits.
- Scene images trigger on meaningful events, with cooldowns, deduplication, budgets and a user on/off/frequency control. Avoid spamming images for routine dialogue.
- Image prompts use scene revision, active cast, reference asset IDs, art style and appearance state; do not include absent characters by default.
- Use **durable PostgreSQL-backed jobs**, not only an in-memory queue. Record idempotency key, owner, request source, state, attempt count, lease, timestamps, error category and resulting asset ID.
- Jobs must support bounded retries/backoff, cancellation, concurrency caps, recovery after restart and failure visibility.
- Chat UI stays responsive while image work runs; completion updates attach to the originating conversation/scene.
- Image-to-image reference conditioning should be tested for consistency; do not promise perfect identity reproduction.
- Store media privately with validated content types/sizes, authorization, safe names, versioning and deletion semantics. Keep image bytes outside relational tables unless the existing design has a justified exception.
- Limit GPU concurrency. If a shared KoboldCpp process causes contention, allow separate configured KoboldCpp text/image instances without changing domain contracts.

## 8. Memory, identity and world rules

- Keep canonical character definition separate from conversation history, extracted memory, relationship state and personality-change proposals.
- Memory records must carry source provenance and access scope (account, user persona, character, conversation/world). Retrieval must enforce scope before semantic ranking.
- Users can inspect, correct, pin and delete memory. Deletions must account for derived embeddings and summaries.
- Persistent personality changes must be proposed, reviewed under configurable policy, versioned and reversible.
- Each scene has explicit participants and presence state. An absent character cannot generate dialogue or be included in a scene image unless explicitly described as a memory/depiction.
- The turn orchestrator must identify which character speaks and persist that attribution.
- Characters may initiate visual/story moments only within user preferences, authorization and resource limits.

## 9. Security, privacy and public-release gates

- Enforce server-side authorization on all account-owned entities and media. Do not rely on UI hiding controls.
- Protect against SSRF via provider URLs, path traversal in uploads, unsafe file types, prompt injection into tools and data leakage through logs.
- Apply per-user generation quotas and size/time limits. Do not expose raw inference endpoints publicly.
- Secure cookies, CSRF protections, HTTPS for remote access, secrets management and safe migration practices.
- Public character sharing requires moderation, reporting, creator attribution, privacy controls and abuse handling before launch.
- Track model and asset licenses, especially restrictions on commercial use. Do not assume all GGUF checkpoints have identical licensing.
- Do not introduce unrestricted background autonomy or uncontrolled self-modification.

## 10. Testing and validation standards

- Use **xUnit** and create a focused, maintainable test structure.
- Add unit tests for domain invariants, prompt construction, visual-trigger policy, memory scoping and job state transitions.
- Add integration tests for EF Core persistence, migrations, authorization, assets, worker recovery and provider routing.
- Use fake/mock inference providers for deterministic CI. Live tests for KoboldCpp/Ollama must be clearly opt-in and never block normal offline unit tests.
- Cover happy paths, malformed responses, cancellation, timeouts, duplicate requests, restart recovery, unauthorized access and provider unavailability.
- For UI changes, validate component behavior, accessibility and representative desktop/mobile layouts where tooling permits.
- Never use invented benchmark results. Report actual context, quantization, model, hardware, memory use and latency for performance claims.
- Suggested baseline commands (after creating the new solution):
  - `dotnet restore Persona.slnx`
  - `dotnet build Persona.slnx -warnaserror`
  - `dotnet test Persona.slnx`
  - `dotnet format Persona.slnx --verify-no-changes`
- Create `Persona.slnx` as part of the new foundation; document any deliberate naming changes. Do not create fake pass results.

## 11. Documentation and roadmap discipline

- Maintain the charter, technology stack, outline/requirements, phased milestone plan, changelog and ADRs as affected by each change.
- Record major choices in ADRs: inference routing, KoboldCpp/Ollama adapter contract, background job persistence, asset storage, memory scoping and visual identity.
- Keep requirement IDs and acceptance tests traceable in issues/PRs and milestone reports.
- For each increment provide a changed-file manifest and suggested Git commit message.
- Do not rewrite the charter or roadmap without identifying the rationale and impact.

## 12. Milestone discipline

Follow the roadmap in `docs/PROJECT_OUTLINE_AND_REQUIREMENTS.md`:

- **P0** clean-slate foundation and infrastructure validation.
- **P1** character creation and Avatar Studio.
- **P2** persistent streaming conversations and user personas.
- **P3** automatic conversational images.
- **P4** visual continuity.
- **P5** memory and personality development.
- **P6** multi-character conversations/worlds.
- **P7** bounded autonomy and relationships.
- **P8** discovery/community.

The initial milestone is **P0 clean-slate foundation**. Do not skip ahead or silently mark phases done. A phase is complete only when its exit tests pass.

## 13. Required response format for development work

Use this concise but auditable structure:

1. **Milestone and requirement IDs**
2. **What changed** and why
3. **Files changed** (each path)
4. **Architecture/data/security impact**
5. **Validation performed** (exact commands, results, and unrun checks)
6. **Acceptance criteria status** (passed / failed / not tested)
7. **Documentation and ADR updates**
8. **Known limitations and next bounded task**
9. **Suggested Git commit message**

If blocked, provide the best partial work and a precise reason; do not claim completion or conceal missing access.

## 14. Clean-slate mandate and initial task boundary

- **This is a restart from zero.** Do not preserve, migrate, or integrate the old Persona application code or data.
- Retain Git history if working in an existing repository, but treat prior commits as archival reference only. Do not delete history.
- If the checkout contains old source, work in a clean branch/tree or replace it only when the user has explicitly designated that tree for reset; avoid destructive operations on unrelated work.
- New tests, schema and APIs should be designed for the new charter, not constrained by old compatibility.


The first Copilot Code task is **P0 clean-slate foundation**. Create a new solution skeleton, foundational documentation and validation workflow, minimal runnable web host, and first tests. Validate build/test results. Do not import old Persona source or migrate its database. Do not advance into P1 Avatar Studio until P0 exit criteria are met.
