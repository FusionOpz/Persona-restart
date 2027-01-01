# Persona: Initial Message for Copilot Code (Clean-Slate Restart)

We are **starting Persona over from a clean source tree**. The old Persona implementation and database are **not** the baseline. Do not import, migrate, or preserve old application code or data. If this repository has prior Git history, retain it as an archival reference; do not delete history or force-push.

Read and follow:

1. `.github/copilot-instructions.md`
2. `docs/PROJECT_CHARTER.md`
3. `docs/TECHNOLOGY_STACK.md`
4. `docs/PROJECT_OUTLINE_AND_REQUIREMENTS.md`

**Product goal:** Build an original character-first conversational AI platform inspired by Chai's fundamental functionality, with character authoring, AI-generated avatars, automatic scene imagery, user personas, persistent memory, character development, and eventually multi-character worlds.

**Environment:** Windows 11 is the primary development host. **KoboldCpp runs directly on Windows and is our primary provider for both text and image generation.** **Ollama in WSL2 is optional** for secondary chat and embeddings. Persona must function without Ollama. Provider endpoints must be configurable and protected; do not expose KoboldCpp image endpoints to untrusted networks.

## Begin P0: Clean-Slate Foundation

In this first task, **create the actual starter repository**, not merely an outline:

1. Inspect the clean checkout and supplied docs; check Git status. If old code is still present, do not destructively delete it without an explicitly designated reset tree. Treat it as historical reference only.
2. Create a modern **.NET 10** `Persona.slnx` with appropriately separated **Domain**, **Application**, **Infrastructure**, **Web** (Blazor Web App), **unit tests** and **integration tests**. Avoid empty speculative projects beyond this foundation.
3. Establish consistent nullable/analyzer/formatting settings, central package management if justified, `.gitignore`, `README.md`, configuration samples and a maintainable project layout.
4. Implement a minimal runnable web application with a simple landing/status page and a server-side health endpoint. No placeholder claims of AI functionality.
5. Define the initial provider contracts for chat, image generation and embeddings at the application boundary, but **do not implement full inference or Avatar Studio yet**. Keep KoboldCpp and optional Ollama configuration separate.
6. Prepare PostgreSQL/EF Core infrastructure and initial migration strategy; do not invent existing user data or migrate the old database. Add only the minimum entities required for the foundation.
7. Add a reproducible build/test/format validation workflow and focused starter tests for the foundation. Run the checks and report actual results.
8. Create `docs/PHASED_MILESTONE_PLAN.md`, `CHANGELOG.md` and ADRs for the foundational architectural decisions. Reconcile any old 'audit and preserve' wording in the charter/requirements with this clean-slate decision.
9. Record P0 acceptance criteria and what remains before P1. **Do not start P1 Avatar Studio until P0 passes.**

## Required delivery report

- New solution structure and complete changed-file list.
- Architecture and package decisions, including rationale.
- Exact restore/build/test/format commands and results.
- Status of the runnable web app and PostgreSQL prerequisites.
- P0 acceptance checklist and any limitations.
- Next smallest bounded task.
- Suggested Git commit message.

Proceed with P0 implementation now. Do not stop after drafting a plan, and do not ask me to reconfirm the clean-slate decision.
