// IndexedChunk - T030
// Azure AI Search document per contracts/search-index-schema.md

namespace SSD.GenAI.DocumentIngestion.Models;

using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;

/// <summary>
/// Represents a text chunk stored in the Azure AI Search index.
/// Per contracts/search-index-schema.md.
/// </summary>
public sealed class IndexedChunk
{
    /// <summary>
    /// Unique chunk ID: {documentId}_{sequence}_{indexVersion}.
    /// Key field.
    /// </summary>
    [SimpleField(IsKey = true)]
    public required string Id { get; init; }

    /// <summary>
    /// Parent document reference for filtering/deletion.
    /// Filterable.
    /// </summary>
    [SimpleField(IsFilterable = true)]
    public required string DocumentId { get; init; }

    /// <summary>
    /// Plain text chunk content (searchable with English analyzer).
    /// </summary>
    [SearchableField(AnalyzerName = LexicalAnalyzerName.Values.EnMicrosoft)]
    public required string Content { get; init; }

    /// <summary>
    /// Embedding from text-embedding-3-small (1536 dimensions).
    /// Vector field with HNSW.
    /// </summary>
    [VectorSearchField(
        VectorSearchDimensions = 1536,
        VectorSearchProfileName = "default-vector-profile")]
    public required float[] ContentVector { get; init; }

    /// <summary>
    /// Role-based access control list.
    /// Filterable collection.
    /// </summary>
    [SimpleField(IsFilterable = true)]
    public required string[] AllowedRoles { get; init; }

    /// <summary>
    /// Chunk position within document (0-based).
    /// Sortable.
    /// </summary>
    [SimpleField(IsSortable = true)]
    public required int Sequence { get; init; }

    /// <summary>
    /// Source page number (if applicable).
    /// Filterable and sortable.
    /// </summary>
    [SimpleField(IsFilterable = true, IsSortable = true)]
    public int? PageNumber { get; init; }

    /// <summary>
    /// Index version for reindexing operations.
    /// Filterable.
    /// </summary>
    [SimpleField(IsFilterable = true)]
    public required string IndexVersion { get; init; }

    /// <summary>
    /// Document content hash for idempotency.
    /// Filterable.
    /// </summary>
    [SimpleField(IsFilterable = true)]
    public required string ContentHash { get; init; }

    /// <summary>
    /// Indexing timestamp.
    /// Filterable and sortable.
    /// </summary>
    [SimpleField(IsFilterable = true, IsSortable = true)]
    public DateTimeOffset ProcessedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Creates an IndexedChunk from an EmbeddedChunk.
    /// </summary>
    public static IndexedChunk FromEmbeddedChunk(EmbeddedChunk embeddedChunk)
    {
        var chunk = embeddedChunk.Chunk;
        return new IndexedChunk
        {
            Id = chunk.ChunkId,
            DocumentId = chunk.DocumentId,
            Content = chunk.Content,
            ContentVector = embeddedChunk.Embedding,
            AllowedRoles = chunk.AllowedRoles,
            Sequence = chunk.Sequence,
            PageNumber = chunk.PageNumber,
            IndexVersion = chunk.IndexVersion,
            ContentHash = chunk.ContentHash,
            ProcessedAt = embeddedChunk.GeneratedAt
        };
    }
}
