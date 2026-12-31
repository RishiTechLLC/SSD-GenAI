// ISearchIndexService - T050
// Interface for search index operations

namespace SSD.GenAI.DocumentIngestion.Services;

using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Service for indexing and deleting document chunks.
/// Per contracts/search-index-schema.md.
/// </summary>
public interface ISearchIndexService
{
    /// <summary>
    /// Indexes a batch of embedded chunks.
    /// Per research.md: Batch operations for efficiency.
    /// </summary>
    /// <param name="chunks">Embedded chunks to index.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task IndexChunksAsync(IReadOnlyList<EmbeddedChunk> chunks, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes all chunks for a document.
    /// Used during document deletion and re-upload.
    /// </summary>
    /// <param name="documentId">Document ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task DeleteDocumentChunksAsync(string documentId, CancellationToken cancellationToken);
}

/// <summary>
/// Service for content safety scanning.
/// Per research.md section 4: Azure AI Content Safety Prompt Shields.
/// </summary>
public interface IContentSafetyService
{
    /// <summary>
    /// Scans text for prompt injection attacks.
    /// </summary>
    /// <param name="text">Text to scan.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Content safety result.</returns>
    Task<ContentSafetyResult> ScanForPromptInjectionAsync(string text, CancellationToken cancellationToken);
}
