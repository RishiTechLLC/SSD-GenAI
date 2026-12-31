// SearchIndexService - T056
// Azure AI Search indexing per contracts/search-index-schema.md

namespace SSD.GenAI.DocumentIngestion.Services;

using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Service for indexing document chunks in Azure AI Search.
/// Per contracts/search-index-schema.md.
/// </summary>
public sealed class SearchIndexService : ISearchIndexService
{
    private const int IndexBatchSize = 100;

    private readonly SearchClient _searchClient;
    private readonly ILogger<SearchIndexService> _logger;

    public SearchIndexService(SearchClient searchClient, ILogger<SearchIndexService> logger)
    {
        _searchClient = searchClient ?? throw new ArgumentNullException(nameof(searchClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task IndexChunksAsync(IReadOnlyList<EmbeddedChunk> chunks, CancellationToken cancellationToken)
    {
        if (chunks.Count == 0)
        {
            return;
        }

        using var activity = TelemetryConfiguration.StartProcessingActivity("IndexChunks", chunks[0].Chunk.DocumentId);

        // Convert to index documents
        var indexDocuments = chunks.Select(IndexedChunk.FromEmbeddedChunk).ToList();

        // Index in batches
        for (var i = 0; i < indexDocuments.Count; i += IndexBatchSize)
        {
            var batch = indexDocuments.Skip(i).Take(IndexBatchSize).ToList();

            await RetryPolicies.ExecuteWithRetryAsync(
                async () =>
                {
                    var response = await _searchClient.MergeOrUploadDocumentsAsync(
                        batch,
                        cancellationToken: cancellationToken).ConfigureAwait(false);

                    // Check for failures
                    var failures = response.Value.Results.Where(r => !r.Succeeded).ToList();
                    if (failures.Count > 0)
                    {
                        _logger.LogWarning(
                            "Failed to index {FailureCount} documents: {Errors}",
                            failures.Count,
                            string.Join(", ", failures.Select(f => f.ErrorMessage)));
                    }

                    return response;
                },
                cancellationToken: cancellationToken).ConfigureAwait(false);

            _logger.LogInformation(
                "Indexed batch {BatchNumber}/{TotalBatches}, documents: {DocCount}",
                (i / IndexBatchSize) + 1,
                (indexDocuments.Count + IndexBatchSize - 1) / IndexBatchSize,
                batch.Count);
        }

        _logger.LogInformation(
            "Indexed {TotalCount} chunks for document {DocumentId}",
            indexDocuments.Count,
            chunks[0].Chunk.DocumentId);
    }

    public async Task DeleteDocumentChunksAsync(string documentId, CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("DeleteChunks", documentId);

        // Find all chunks for this document
        var searchOptions = new SearchOptions
        {
            Filter = $"documentId eq '{EscapeODataValue(documentId)}'",
            Select = { "id" },
            Size = 1000
        };

        var chunkIds = new List<string>();

        var searchResults = await _searchClient.SearchAsync<IndexedChunk>("*", searchOptions, cancellationToken)
            .ConfigureAwait(false);

        await foreach (var doc in searchResults.Value.GetResultsAsync().ConfigureAwait(false))
        {
            chunkIds.Add(doc.Document.Id);
        }

        if (chunkIds.Count == 0)
        {
            _logger.LogInformation("No chunks found for document {DocumentId}", documentId);
            return;
        }

        // Delete in batches
        for (var i = 0; i < chunkIds.Count; i += IndexBatchSize)
        {
            var batch = chunkIds.Skip(i).Take(IndexBatchSize).ToList();
            var deleteActions = batch.Select(id => new { id }).ToList();

            await RetryPolicies.ExecuteWithRetryAsync(
                async () => await _searchClient.DeleteDocumentsAsync(
                    "id",
                    batch,
                    cancellationToken: cancellationToken).ConfigureAwait(false),
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        _logger.LogInformation(
            "Deleted {ChunkCount} chunks for document {DocumentId}",
            chunkIds.Count,
            documentId);
    }

    private static string EscapeODataValue(string value)
    {
        return value.Replace("'", "''");
    }
}
