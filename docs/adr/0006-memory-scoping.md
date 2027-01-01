# ADR-0006: Memory scoping enforced before semantic ranking

- **Status:** Proposed. Implementation in P5. Revisit when P5 begins.
- **Date:** 2027-01-01
- **Requirements:** FR-02.4, FR-07.1–FR-07.6, NFR-02, AT-10

## Context

Characters recall experiences across conversations. Leaking memory between accounts, user personas or unrelated
worlds is a privacy failure. Vector similarity search can surface any row unless it is filtered first.

## Decision (proposed)

1. Every memory carries source provenance (message or revision ids) and an explicit scope: account, user persona,
   character, and optionally conversation or world.
2. Retrieval applies the authorization and scope filter **in the SQL predicate before** vector ranking
   (pgvector). It never filters top-k results after ranking.
3. Cross-persona sharing is off by default and requires an explicit user setting (FR-02.4).
4. Embeddings record the embedding model and dimensions. Changing the model triggers a re-index, not a silent
   mix of vectors.
5. Deleting a memory also deletes its embeddings and any derived summaries.
6. Canonical character definitions, memories, relationship state and personality-change proposals are separate
   records. Durable identity changes go through proposal → approval → versioned revision.

## Open points

- Embedding provider: KoboldCpp reported `embeddings=false` in the P0 check, so either load a KoboldCpp embedding
  model or route `Embedding` to optional Ollama. The choice needs a retrieval-quality benchmark.
