// IndexChunksActivity - T064
// Durable Functions activity for search index operations (fan-in)

namespace SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Activity function for indexing embedded chunks.
/// Per contracts/search-index-schema.md.
/// Used as fan-in target in Durable Functions orchestration.
/// </summary>
public sealed class IndexChunksActivity
{
    private readonly ISearchIndexService _indexService;
    private readonly ILogger<IndexChunksActivity> _logger;

    public IndexChunksActivity(ISearchIndexService indexService, ILogger<IndexChunksActivity> logger)
    {
        _indexService = indexService ?? throw new ArgumentNullException(nameof(indexService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(IndexChunksActivity))]
    public async Task<IndexChunksResult> Run(
        [ActivityTrigger] IndexChunksInput input,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("IndexChunks", input.DocumentId);

        _logger.LogInformation(
            "Indexing {ChunkCount} chunks for document {DocumentId}",
            input.Chunks.Count,
            input.DocumentId);

        await _indexService.IndexChunksAsync(input.Chunks, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Indexing complete for document {DocumentId}",
            input.DocumentId);

        return new IndexChunksResult
        {
            DocumentId = input.DocumentId,
            ChunkCount = input.Chunks.Count,
            ChunkIds = input.Chunks.Select(c => c.Chunk.ChunkId).ToArray()
        };
    }
}

/// <summary>
/// Input for IndexChunksActivity.
/// </summary>
public sealed class IndexChunksInput
{
    public required string DocumentId { get; init; }
    public required IReadOnlyList<EmbeddedChunk> Chunks { get; init; }
}

/// <summary>
/// Output from IndexChunksActivity.
/// </summary>
public sealed class IndexChunksResult
{
    public required string DocumentId { get; init; }
    public int ChunkCount { get; init; }
    public required string[] ChunkIds { get; init; }
}

/// <summary>
/// Activity function for deleting document chunks from index.
/// </summary>
public sealed class DeleteDocumentChunksActivity
{
    private readonly ISearchIndexService _indexService;
    private readonly ILogger<DeleteDocumentChunksActivity> _logger;

    public DeleteDocumentChunksActivity(ISearchIndexService indexService, ILogger<DeleteDocumentChunksActivity> logger)
    {
        _indexService = indexService ?? throw new ArgumentNullException(nameof(indexService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(DeleteDocumentChunksActivity))]
    public async Task Run(
        [ActivityTrigger] string documentId,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("DeleteChunks", documentId);

        _logger.LogInformation("Deleting chunks for document {DocumentId}", documentId);

        await _indexService.DeleteDocumentChunksAsync(documentId, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Chunks deleted for document {DocumentId}", documentId);
    }
}
