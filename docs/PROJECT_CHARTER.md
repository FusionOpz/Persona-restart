# Persona Project Charter

**Status:** Revised charter for adoption  
**Project:** Persona  
**Document:** `docs/PROJECT_CHARTER.md`  
**Purpose:** Product and engineering source of truth for development with Copilot Code

## 1. Mission

Build **Persona**, an original, character-first conversational AI platform inspired by the core functionality of Chai AI, but with Persona's own interface, identity, architecture, and capabilities. Users create, customize, discover, and converse with persistent AI characters. Characters maintain distinct identities, remember experiences, and can develop over time. Conversations can automatically produce relevant images, and characters have AI-generated avatars that anchor consistent visual depiction.

**Product principle:** Prioritize compelling, coherent character conversations over generic assistant behavior. Match the *fundamental experience*, not Chai's branding, proprietary implementation, or exact interface.

## 2. Decisions and Scope

### Adopted requirements

1. **Option B:** Chai-inspired fundamental functionality with an original Persona UI and additional capabilities; not a pixel-perfect clone.
2. **Character-first experience:** Create, edit, browse, and converse with AI characters.
3. **User personas:** Support multiple user identities selectable per conversation.
4. **Persistent conversations and memory:** Retain history and meaningful context across sessions; distinguish memories from defining character traits.
5. **Character development:** Characters may evolve through interactions, with transparent, controllable changes to persistent identity.
6. **Automatic conversational images:** Generate scene imagery proactively when meaningful, without requiring explicit user requests; also support on-demand generation.
7. **Avatar generator:** Generate, upload, refine, compare, and select character avatars; use the selected visual identity as reference for scene imagery.
8. **Multi-character/world direction:** Preserve support for multiple characters sharing scenes and worlds, including characters entering or leaving scenes.
9. **Provider independence:** Keep text and image generation behind replaceable interfaces, with local and hosted backends possible.
10. **Web-first architecture:** Build the new clean-slate solution on ASP.NET Core/.NET 10 and Blazor (see `docs/adr/0001-clean-slate-modular-monolith.md`). Earlier Persona code is not a baseline.

### Explicitly not required

- Copying Chai's branding, copyrighted assets, visual design, proprietary models, or private APIs.
- Training a foundation model from scratch to reach the first usable release.
- Making every conversational turn produce an image.
- Allowing uncontrolled character self-modification or unbounded background activity.

### Proposed defaults, adjustable during implementation

- Automatic images **enabled by default**, with user controls for frequency, provider, quality, and disabling.
- Character identity changes are proposed and versioned; durable changes require an explicit policy or user approval.
- Single-character conversations are the first complete end-to-end vertical slice; shared scenes build on the same conversation model.

## 3. Core User Experiences

### 3.1 Character creation and editing

Create a character with a name, description, backstory, stable personality traits, behavioral instructions, greeting, example dialogue, tags, visibility, and visual identity. Preview the character before publishing or saving. Support private characters initially and public discovery when account/privacy infrastructure is ready.

### 3.2 Avatar generation and visual identity

- Generate avatars from structured appearance controls and free-text descriptions.
- Upload a reference image; produce and compare variations; refine and regenerate without deleting previous versions.
- Select a **canonical avatar** and preserve version history, provenance, and references.
- Maintain an appearance profile, reference images, style preferences, outfits, and persistent versus temporary appearance changes.
- Use canonical identity data for conversational imagery; avoid treating a regenerated avatar as an automatic rewrite of history.
- Provide appropriate consent, ownership, moderation, and retention controls for uploaded and generated images.

### 3.3 Conversations

- Stream character responses in a readable, responsive chat UI.
- Persist conversation threads, messages, edits, retries/regenerations, and relevant context.
- Keep character voice and established facts consistent; avoid generic assistant-style replies unless that is the character's role.
- Permit a user persona to be selected per conversation, with its own profile and context.
- Provide explicit controls for resetting, branching, exporting, and deleting conversations as later capabilities.

### 3.4 Automatic scene images

- Detect scene-worthy events such as location changes, new characters, important story beats, and major visual changes.
- Make image generation **opportunistic**, not obligatory; avoid redundant images during ordinary dialogue.
- Derive prompts from the actual scene, active cast, environment, established appearances, and visual style.
- Run image generation as a durable application job so chat remains usable; attach completed results to the originating conversation and scene.
- Let characters initiate a visual moment within conversation, subject to user settings and resource limits.
- Provide on-demand generation, retry, cancellation, visibility of progress/errors, and controls over automatic generation.
- Preserve visual continuity as a design goal, while acknowledging that generative models cannot guarantee perfect identity consistency.

### 3.5 Memory and character growth

Separate immutable or explicitly editable **character definition**, episodic **conversation history**, extracted **long-term memories**, **relationships**, and proposed **personality development**. Memories must be attributable to sources and scoped to the relevant character, user persona, and conversation/world. Avoid leaking private information between users or unrelated threads. Allow inspection, correction, deletion, and approval/rejection of proposed persistent changes.

### 3.6 Multi-character scenes and worlds

A conversation may contain several characters with independent voices, memories, and participation states. Characters can enter, leave, and react to one another. A world provides reusable scene/environment context without replacing individual character identity. Multi-character orchestration must avoid speaking for absent characters or confusing speaker attribution.

### 3.7 Discovery and community

Provide character search, tags/categories, favorites, and browsing. Later support public character profiles, creator attribution, sharing, reporting, and moderation. Do not launch public sharing without authorization and abuse controls.

## 4. Architectural Principles

1. **Modular monolith first:** Maintain clean domain, application, infrastructure, and web boundaries; split deployments only when justified.
2. **Provider abstractions:** Define text inference, image inference, embeddings/retrieval, and asset storage contracts independent of specific vendors.
3. **Durable data model:** Treat character definitions, avatar revisions, conversation events, memories, scene images, and background jobs as separately identifiable records.
4. **Async application processing:** Queue image jobs with idempotency, bounded retries, cancellation, status, and failure recovery. This is application behavior, not a promise that Copilot performs work after a chat ends.
5. **Deterministic orchestration around probabilistic models:** Explicit state transitions, prompt assembly, validation, and persistence; model output must not directly mutate trusted state.
6. **Security and privacy by design:** Authentication/authorization, per-owner access checks, input validation, secure secrets, abuse controls, data deletion, and safe handling of generated/uploaded media.
7. **Observability:** Structured logs, traceable generation requests, costs/latency, model identifiers, and failure diagnostics without unnecessary logging of private conversation contents.
8. **Portability:** Prefer deployable ASP.NET Core services and containerized dependencies; support local development and Docker deployment.
9. **Maintainability:** Version contracts, document architectural decisions, and write tests for domain behavior and integrations.

## 5. Logical Subsystems

These are **logical boundaries**, not mandates for separate projects:

- **Characters:** Definitions, traits, greetings, ownership, visibility.
- **User Personas:** User-controlled identity profiles and conversation selection.
- **Conversations:** Threads, messages, streaming, regeneration, scene membership.
- **Inference:** Provider routing, prompts, generation settings, failures.
- **Memory:** Episodic/semantic memory, retrieval, provenance, privacy.
- **Personality:** Stable traits, proposed evolution, approvals, revisions.
- **Visual:** Shared image provider integration and asset management.
- **Visual.Avatar:** Generation, uploads, variations, canonical references.
- **Visual.Scenes:** Trigger decisions, visual continuity, asynchronous jobs.
- **Worlds:** Locations, scenes, cast, participation, shared context.
- **Discovery:** Search, favorites, publishing, moderation.

## 6. Technical Baseline

Start a **new clean-slate Persona solution**; historical source is reference only:

- **Application stack:** .NET 10, ASP.NET Core, Blazor.
- **Persistence direction:** PostgreSQL and Entity Framework Core.
- **Deployment direction:** Docker-compatible.
- **Inference:** Pluggable local/hosted text and image providers; Ollama is a candidate local text provider, not a mandatory dependency.

**Clean-slate rule:** Establish new source, projects, tests, migrations and documentation from zero. Historical Persona code and data are not compatibility requirements. Retain Git history as reference where applicable.

## 7. Delivery Roadmap

### P0: Clean-slate foundation and alignment
Create the new solution, tests, configuration and documentation from zero. No old code or data is imported or migrated; Git history is retained as an archive only. Validate the build/test baseline and the KoboldCpp (text and image) and optional Ollama providers. Produce a phased implementation plan (`docs/PHASED_MILESTONE_PLAN.md`) and ADRs for significant choices.

**Exit:** New runnable solution, reproducible build/tests, initial architecture decisions and prioritized backlog.

### P1: Character creator, profiles, and avatars
Complete character CRUD, appearance profiles, avatar generation/upload/variations, canonical selection, and asset history.

**Exit:** A user can create a character, generate/select an avatar, reopen it, and retain the same visual identity.

### P2: Character-first conversations
Complete streaming text, persistent threads, retries, user persona selection, and coherent character prompting.

**Exit:** A character remains consistent across reloads and separate sessions; conversation history survives restart.

### P3: Automatic conversational imagery
Implement scene-event detection, prompt construction, job queue, provider abstraction, image display, user controls, and failure handling.

**Exit:** A meaningful scene change can trigger a relevant image without blocking chat; routine dialogue does not flood images.

### P4: Visual continuity
Reference-based scene composition, appearance-state tracking, avatar revisions, and visual consistency tests.

**Exit:** Repeated scenes use the correct canonical character references and preserve documented appearance state as reliably as the selected model permits.

### P5: Memory and personality development
Implement scoped memory extraction/retrieval, correction/deletion, personality change proposals, and approval/versioning.

**Exit:** A character recalls permitted prior experiences without cross-user leakage; proposed identity changes are inspectable and reversible.

### P6: Multi-character conversations and worlds
Implement cast management, per-character state, participation, world/scene context, and turn orchestration.

**Exit:** Multiple characters can converse in one scene while absent characters remain silent and memories stay properly scoped.

### P7: Character autonomy and evolving relationships
Add bounded character-initiated actions, relationship evolution, and configurable automation policies.

**Exit:** Autonomous behavior is opt-in/controllable, auditable, resource-bounded, and reversible where applicable.

### P8: Discovery and community
Add publishing, search, creator profiles, favorites, reporting, and moderation.

**Exit:** Public/private access boundaries and moderation flows are tested before community release.

Phases express dependency order, **not delivery dates**. Adjust sequencing only with documented justification and acceptance gates.

## 8. Nonfunctional Acceptance Criteria

Every feature must address:

- **Correctness:** Automated tests for state transitions, access rules, and persistence.
- **Privacy:** No unauthorized memory, avatar, or conversation access across accounts.
- **Resilience:** Timeouts, provider failures, retries, and application restarts do not corrupt records.
- **UX:** Clear progress and error states; chat remains responsive during image jobs.
- **Cost/resource control:** Configurable limits, concurrency caps, and no uncontrolled generation loops.
- **Accessibility:** Keyboard navigation, usable contrast, meaningful image descriptions where applicable.
- **Traceability:** Record which model/provider and input context produced an asset, subject to privacy policy.
- **Portability:** Configuration via environment/secrets; reproducible local and container deployment.

## 9. Instructions for Copilot Code

When implementing work under this charter:

1. **Read the repository first.** Do not invent existing files, claim tests ran without running them, or rewrite working subsystems without justification.
2. **Implement one bounded milestone task at a time.** State scope, impacted components, dependencies, and acceptance tests.
3. **Deliver complete integrated changes**, not disconnected examples. Include migrations, DI registration, UI wiring, tests, and documentation when affected.
4. **Protect data created by the new implementation.** Use explicit, reviewed migrations and upgrade paths for schema changes. No compatibility with the pre-restart codebase or database is required.
5. **Keep providers replaceable** and keep prompts/configuration outside domain entities where appropriate.
6. **Test behavior**, including successful flows, invalid inputs, authorization, cancellation, retries, and persistence across restart.
7. **Report exactly what was verified:** commands run, pass/fail results, and environment-dependent checks not executed.
8. **For each change, list changed files, update the roadmap/changelog/ADRs as relevant, and propose a descriptive Git commit message.**
9. **Do not advance milestones silently.** Compare completed work with exit criteria before recommending the next task.
10. **Prefer original Persona branding and UI.** Use Chai only as a functional inspiration, never as a source of copied protected assets.

## 10. Success Definition

Persona succeeds when a user can create a distinctive character with an AI-generated avatar, converse naturally using a chosen user persona, return to an enduring conversation, see relevant images appear automatically, and trust that the character's appearance, memories, and personality remain coherent and controllable. Later, multiple characters can share persistent scenes and worlds, and the platform can support discovery and community participation without compromising privacy or character integrity.

---

**Charter status:** Clean-slate project baseline. P0 creates and validates the new repository foundation.
