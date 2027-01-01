namespace Persona.Application.Inference;

/// <summary>
/// Operations that are routed to an inference provider independently (FR-10.5).
/// Each operation is configured explicitly; there is no implicit provider fallback (FR-10.6).
/// </summary>
public enum InferenceOperation
{
    Conversation,
    MemoryExtraction,
    Embedding,
    AvatarImage,
    SceneImage,
}
