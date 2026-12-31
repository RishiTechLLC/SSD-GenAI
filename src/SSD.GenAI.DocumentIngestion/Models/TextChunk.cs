// TextChunk - T029
// Text chunk entity per data-model.md with sequence (0-based monotonic)

namespace SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Represents a text segment from a document before embedding.
/// Per data-model.md Chunk entity.
/// </summary>
public sealed class TextChunk
{
    /// <summary>
    /// Unique chunk identifier. Format: {documentId}_{sequence}_{indexVersion}.
    /// </summary>
    public required string ChunkId { get; init; }

    /// <summary>
    /// Parent document reference.
    /// </summary>
    public required string DocumentId { get; init; }

    /// <summary>
    /// Plain text content.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Position in document (0-based, monotonically increasing).
    /// </summary>
    public required int Sequence { get; init; }

    /// <summary>
    /// Approximate token count.
    /// </summary>
    public int TokenCount { get; init; }

    /// <summary>
    /// Source page number (if applicable).
    /// </summary>
    public int? PageNumber { get; init; }

    /// <summary>
    /// Roles permitted to access (inherited from document).
    /// </summary>
    public required string[] AllowedRoles { get; init; }

    /// <summary>
    /// Index version identifier.
    /// </summary>
    public required string IndexVersion { get; init; }

    /// <summary>
    /// Document content hash for idempotency.
    /// </summary>
    public required string ContentHash { get; init; }

    /// <summary>
    /// Creates a new text chunk.
    /// </summary>
    public static TextChunk Create(
        string documentId,
        string content,
        int sequence,
        int tokenCount,
        string[] allowedRoles,
        string indexVersion,
        string contentHash,
        int? pageNumber = null)
    {
        return new TextChunk
        {
            ChunkId = $"{documentId}_{sequence}_{indexVersion}",
            DocumentId = documentId,
            Content = content,
            Sequence = sequence,
            TokenCount = tokenCount,
            AllowedRoles = allowedRoles,
            IndexVersion = indexVersion,
            ContentHash = contentHash,
            PageNumber = pageNumber
        };
    }
}

/// <summary>
/// Represents a text chunk with its embedding vector.
/// </summary>
public sealed class EmbeddedChunk
{
    /// <summary>
    /// The original text chunk.
    /// </summary>
    public required TextChunk Chunk { get; init; }

    /// <summary>
    /// The embedding vector (1536 dimensions for text-embedding-3-small).
    /// </summary>
    public required float[] Embedding { get; init; }

    /// <summary>
    /// Timestamp when embedding was generated.
    /// </summary>
    public DateTimeOffset GeneratedAt { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Input for embedding generation activity.
/// </summary>
public sealed record EmbeddingInput(
    TextChunk Chunk,
    int ChunkIndex,
    int TotalChunks);
