// IdempotencyService - T057
// Content hash deduplication per data-model.md IdempotencyRecord

namespace SSD.GenAI.DocumentIngestion.Infrastructure;

using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Logging;

/// <summary>
/// Service for idempotency checking using content hashes.
/// Per data-model.md IdempotencyRecord entity.
/// </summary>
public sealed class IdempotencyService
{
    private const string TableName = "idempotency";
    private static readonly TimeSpan RecordTtl = TimeSpan.FromDays(90);

    private readonly TableClient _tableClient;
    private readonly ILogger<IdempotencyService> _logger;

    public IdempotencyService(TableServiceClient tableServiceClient, ILogger<IdempotencyService> logger)
    {
        _tableClient = tableServiceClient?.GetTableClient(TableName)
            ?? throw new ArgumentNullException(nameof(tableServiceClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Checks if a document with this content hash has already been processed.
    /// </summary>
    /// <param name="contentHash">SHA-256 hash of document content.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Existing record if found, null otherwise.</returns>
    public async Task<IdempotencyRecord?> GetExistingAsync(string contentHash, CancellationToken cancellationToken)
    {
        var partitionKey = ContentHasher.GetPartitionKey(contentHash);

        try
        {
            var response = await _tableClient.GetEntityAsync<IdempotencyRecord>(
                partitionKey,
                contentHash,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            var record = response.Value;

            // Check if expired
            if (record.ExpiresAt < DateTimeOffset.UtcNow)
            {
                _logger.LogDebug("Found expired idempotency record for hash {Hash}", contentHash[..8]);
                return null;
            }

            _logger.LogInformation(
                "Found existing idempotency record for hash {Hash}, documentId: {DocumentId}",
                contentHash[..8],
                record.DocumentId);

            return record;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    /// <summary>
    /// Records a successful processing result for idempotency.
    /// </summary>
    public async Task RecordSuccessAsync(
        string contentHash,
        string documentId,
        string jobId,
        string[] chunkIds,
        string indexVersion,
        CancellationToken cancellationToken)
    {
        var record = new IdempotencyRecord
        {
            PartitionKey = ContentHasher.GetPartitionKey(contentHash),
            RowKey = contentHash,
            DocumentId = documentId,
            JobId = jobId,
            ChunkIds = System.Text.Json.JsonSerializer.Serialize(chunkIds),
            IndexVersion = indexVersion,
            ProcessedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.Add(RecordTtl)
        };

        await _tableClient.UpsertEntityAsync(record, cancellationToken: cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Recorded idempotency for hash {Hash}, documentId: {DocumentId}, chunks: {ChunkCount}",
            contentHash[..8],
            documentId,
            chunkIds.Length);
    }

    /// <summary>
    /// Deletes an idempotency record.
    /// </summary>
    public async Task DeleteAsync(string contentHash, CancellationToken cancellationToken)
    {
        var partitionKey = ContentHasher.GetPartitionKey(contentHash);

        try
        {
            await _tableClient.DeleteEntityAsync(
                partitionKey,
                contentHash,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            _logger.LogInformation("Deleted idempotency record for hash {Hash}", contentHash[..8]);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Already deleted, ignore
        }
    }

    /// <summary>
    /// Ensures the idempotency table exists.
    /// </summary>
    public async Task EnsureTableExistsAsync(CancellationToken cancellationToken)
    {
        await _tableClient.CreateIfNotExistsAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Idempotency record stored in Azure Table Storage.
/// Per data-model.md IdempotencyRecord.
/// </summary>
public sealed class IdempotencyRecord : ITableEntity
{
    /// <summary>
    /// First 2 characters of content hash (partition key).
    /// </summary>
    public string PartitionKey { get; set; } = string.Empty;

    /// <summary>
    /// Full SHA-256 content hash (row key).
    /// </summary>
    public string RowKey { get; set; } = string.Empty;

    /// <summary>
    /// Associated document ID.
    /// </summary>
    public string DocumentId { get; set; } = string.Empty;

    /// <summary>
    /// Processing job ID.
    /// </summary>
    public string JobId { get; set; } = string.Empty;

    /// <summary>
    /// JSON array of chunk IDs.
    /// </summary>
    public string ChunkIds { get; set; } = string.Empty;

    /// <summary>
    /// Index version used.
    /// </summary>
    public string IndexVersion { get; set; } = string.Empty;

    /// <summary>
    /// Processing timestamp.
    /// </summary>
    public DateTimeOffset ProcessedAt { get; set; }

    /// <summary>
    /// TTL for cleanup (90 days from processed).
    /// </summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>
    /// ETag for optimistic concurrency.
    /// </summary>
    public ETag ETag { get; set; }

    /// <summary>
    /// Last modified timestamp.
    /// </summary>
    public DateTimeOffset? Timestamp { get; set; }

    /// <summary>
    /// Gets the chunk IDs as an array.
    /// </summary>
    public string[] GetChunkIds()
    {
        return string.IsNullOrEmpty(ChunkIds)
            ? []
            : System.Text.Json.JsonSerializer.Deserialize<string[]>(ChunkIds) ?? [];
    }
}
