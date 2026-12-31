// ICacheInvalidationService - T092
// Interface for cache invalidation

namespace SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Service for invalidating semantic cache entries.
/// Per constitution IX: Cache invalidation on document changes.
/// </summary>
public interface ICacheInvalidationService
{
    /// <summary>
    /// Invalidates all cache entries for a document.
    /// Per research.md section 8: PUBLISH notifies subscribers, DELETE removes entries.
    /// </summary>
    /// <param name="documentId">Document ID to invalidate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Number of cache entries invalidated.</returns>
    Task<int> InvalidateDocumentAsync(string documentId, CancellationToken cancellationToken);

    /// <summary>
    /// Invalidates cache entries for multiple documents.
    /// </summary>
    /// <param name="documentIds">Document IDs to invalidate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Total number of cache entries invalidated.</returns>
    Task<int> InvalidateDocumentsAsync(IEnumerable<string> documentIds, CancellationToken cancellationToken);
}
