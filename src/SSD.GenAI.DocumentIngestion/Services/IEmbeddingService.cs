// IEmbeddingService - T049
// Interface for embedding generation

namespace SSD.GenAI.DocumentIngestion.Services;

using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Service for generating text embeddings.
/// Per research.md section 2: Azure OpenAI text-embedding-3-small.
/// </summary>
public interface IEmbeddingService
{
    /// <summary>
    /// Generates embedding for a single text chunk.
    /// Used for fan-out pattern in Durable Functions.
    /// </summary>
    /// <param name="chunk">Text chunk to embed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Chunk with embedding vector.</returns>
    Task<EmbeddedChunk> GenerateEmbeddingAsync(TextChunk chunk, CancellationToken cancellationToken);

    /// <summary>
    /// Generates embeddings for multiple chunks in a batch.
    /// Per research.md section 2: Batch size 16.
    /// </summary>
    /// <param name="chunks">Text chunks to embed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Chunks with embedding vectors.</returns>
    Task<IReadOnlyList<EmbeddedChunk>> GenerateEmbeddingsAsync(
        IReadOnlyList<TextChunk> chunks,
        CancellationToken cancellationToken);
}

// EmbeddedChunk is defined in Models/TextChunk.cs
