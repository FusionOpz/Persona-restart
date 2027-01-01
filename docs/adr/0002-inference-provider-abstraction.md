# ADR-0002: Inference provider contracts, routing and KoboldCpp-first integration

- **Status:** Accepted
- **Date:** 2027-01-01
- **Requirements:** FR-10.1, FR-10.4, FR-10.5, FR-10.6, FR-10.7, NFR-01, NFR-07, AT-13, AT-14

## Context

KoboldCpp, running natively on Windows, is the primary engine for text **and** images. Ollama in WSL2 is optional
and may serve secondary chat and embeddings. Persona must run without Ollama. KoboldCpp's `--password` does not
protect its image endpoints. Model output is untrusted.

## Decision

1. **Contracts live in `Persona.Application/Inference`:**
   - `IChatInferenceProvider`: `CompleteAsync`, `StreamAsync` (`IAsyncEnumerable<ChatStreamUpdate>`).
   - `IImageGenerationProvider`: text-to-image, or image-to-image when `ImageReference` is supplied.
   - `IEmbeddingProvider`.
   - `IProviderHealthCheck`: read-only diagnostics that never trigger generation.
   - `InferenceException` with an `InferenceErrorCategory` (unavailable, timeout, unauthorized, invalid model,
     capability not supported, queue rejected, malformed response, cancelled, provider error). These are the
     error categories the UI must be able to distinguish.

   Requests carry a `CorrelationId`. Results carry provider and model identifiers for provenance. Provider
   payload types stay inside Infrastructure adapters.
2. **Separate configuration per provider:** `Inference:KoboldCpp` (enabled by default, `http://127.0.0.1:5001/`)
   and `Inference:Ollama` (disabled by default, `http://127.0.0.1:11434/`). Secrets (`ApiKey`) come only from
   user secrets or environment variables.
3. **Explicit per-operation routing:** `Inference:Routing` maps `Conversation`, `MemoryExtraction`, `Embedding`,
   `AvatarImage` and `SceneImage` to a provider name. Startup validation fails when an operation is routed to an
   unknown or disabled provider, or when image operations are routed to Ollama. Nothing falls back implicitly;
   any future fallback must be configured explicitly and recorded as provenance. `Embedding` stays unrouted until
   the embedding decision is made (KoboldCpp currently reports `embeddings=false`).
4. **Endpoint safety (SSRF):** base URLs come only from trusted configuration. They are validated as absolute
   http(s) URLs with no credentials, query string or fragment. Provider HTTP clients never follow redirects and
   bypass system proxies. Diagnostic responses are limited to 256 KiB, parsed defensively, and clipped before
   display. Endpoint URLs and raw exception text are written to server logs only, never to UI reports.
5. **Diagnostics implemented in P0:** KoboldCpp uses `GET /api/extra/version` (feature flags) and `GET /v1/models`.
   Ollama uses `GET /api/version` and `GET /api/tags`, and makes no calls when disabled. A provider is `Degraded`
   when a capability that routing requires is not reported. Provider status is **not** part of readiness: Persona
   stays up and reports provider failures.
6. **Full chat, image and embedding adapters are not implemented in P0.** They arrive with P1 (images) and
   P2 (chat).

## Consequences

- Reported capabilities are not proof of working workflows. Live verification uses `scripts/Test-KoboldCpp.ps1`
  and the opt-in `LiveProviderSmokeTests`.
- **P0 live finding (2027-01-01, KoboldCpp 1.126.2):** the loaded text model is a reasoning model.
  Non-streaming responses embed `<think>…</think>` inside `message.content`; streaming responses send thinking as
  `delta.reasoning_content` and the reply as `delta.content`. The P2 chat adapter **must** normalize both forms.
  Hidden reasoning must never be persisted or shown as character dialogue by default, and token budgets must
  allow for reasoning tokens.
- **P0 live finding (image model MOSS-Image-SFT-Q8_0):**
  - KoboldCpp reports failed image generations as **HTTP 200 with an empty image** on both `/sdapi/v1/*` and
    `/v1/images/*`. The P1 image adapter must treat empty or non-image payloads as `MalformedResponse`, and a job
    must never be marked successful without a validated asset.
  - `/sdapi/v1/txt2img` produced images (256×256, 8 steps, about 7 s) once the KoboldCpp configuration was fixed.
  - `/sdapi/v1/img2img` never produced an image with this model. **`/v1/images/edits` (multipart with a
    reference image) did.** This model behaves as an instruction-edit model, so the P1 adapter implements
    reference-conditioned generation through `/v1/images/edits`, selected by a configuration setting, with
    `img2img` as an alternative for models that support it. `ImageGenerationRequest.Reference` in the
    application contract is unchanged.
  - Image output became unreliable (empty results, no new generations counted) after the edits call. GPU
    contention with the 27B text model is a likely cause. Options are a smaller text model, image offload
    settings, or a separate KoboldCpp image instance; none of them change domain contracts.

## Verification

Unit tests: `KoboldCppHealthCheckTests`, `OllamaHealthCheckTests`, `InferenceOptionsValidationTests`.
Integration: `WebHostTests.Invalid_inference_routing_prevents_startup` and the status page test. Live:
`LiveProviderSmokeTests` (opt-in).
