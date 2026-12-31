// DocumentDeletionOrchestration - T078
// Durable Functions orchestration for document deletion

namespace SSD.GenAI.DocumentIngestion.Orchestrations;

using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Contracts.SignalRMessages;
using SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;
using SSD.GenAI.DocumentIngestion.Infrastructure;

/// <summary>
/// Orchestrates the document deletion workflow.
/// Per data-model.md Document Delete cascading operations.
/// </summary>
public sealed class DocumentDeletionOrchestration
{
    private readonly ILogger<DocumentDeletionOrchestration> _logger;

    public DocumentDeletionOrchestration(ILogger<DocumentDeletionOrchestration> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(DocumentDeletionOrchestration))]
    public async Task<DeletionResult> Run(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<DeletionInput>()
            ?? throw new InvalidOperationException("Deletion input is required");

        var jobId = context.InstanceId;
        var documentId = input.DocumentId;

        if (!context.IsReplaying)
        {
            _logger.LogInformation(
                "Starting document deletion for {DocumentId}, job {JobId}",
                documentId,
                jobId);
        }

        try
        {
            // Step 1: Delete chunks from search index
            await context.CallActivityAsync(
                nameof(DeleteDocumentChunksActivity),
                documentId);

            // Step 2: Invalidate cache entries
            await context.CallActivityAsync(
                nameof(InvalidateCacheActivity),
                documentId);

            // Step 3: Delete blob from storage
            await context.CallActivityAsync(
                nameof(DeleteBlobActivity),
                new DeleteBlobInput
                {
                    DocumentId = documentId,
                    ContainerName = input.ContainerName,
                    BlobName = input.BlobName
                });

            // Step 4: Delete idempotency record if exists
            if (!string.IsNullOrEmpty(input.ContentHash))
            {
                await context.CallActivityAsync(
                    nameof(DeleteIdempotencyRecordActivity),
                    input.ContentHash);
            }

            // Send completion notification
            var message = new DocumentDeletedMessage
            {
                JobId = jobId,
                DocumentId = documentId,
                ChunksRemoved = input.ChunkCount,
                CacheEntriesInvalidated = 0, // Would be returned from activity
                Timestamp = context.CurrentUtcDateTime
            };

            await context.CallActivityAsync(nameof(SendSignalRDeletedActivity), message);

            if (!context.IsReplaying)
            {
                _logger.LogInformation(
                    "Document deletion completed for {DocumentId}",
                    documentId);
            }

            return new DeletionResult
            {
                Success = true,
                DocumentId = documentId
            };
        }
        catch (Exception ex)
        {
            if (!context.IsReplaying)
            {
                _logger.LogError(ex, "Document deletion failed for {DocumentId}", documentId);
            }

            return new DeletionResult
            {
                Success = false,
                DocumentId = documentId,
                ErrorMessage = ex.Message
            };
        }
    }
}

/// <summary>
/// Input for DocumentDeletionOrchestration.
/// </summary>
public sealed class DeletionInput
{
    public required string DocumentId { get; init; }
    public required string ContainerName { get; init; }
    public required string BlobName { get; init; }
    public string? ContentHash { get; init; }
    public int ChunkCount { get; init; }
}

/// <summary>
/// Result of document deletion.
/// </summary>
public sealed class DeletionResult
{
    public bool Success { get; init; }
    public required string DocumentId { get; init; }
    public string? ErrorMessage { get; init; }
}

/// <summary>
/// Activity for deleting blob from storage.
/// </summary>
public sealed class DeleteBlobActivity
{
    private readonly Azure.Storage.Blobs.BlobServiceClient _blobClient;
    private readonly ILogger<DeleteBlobActivity> _logger;

    public DeleteBlobActivity(
        Azure.Storage.Blobs.BlobServiceClient blobClient,
        ILogger<DeleteBlobActivity> logger)
    {
        _blobClient = blobClient;
        _logger = logger;
    }

    [Function(nameof(DeleteBlobActivity))]
    public async Task Run(
        [ActivityTrigger] DeleteBlobInput input,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("DeleteBlob", input.DocumentId);

        var containerClient = _blobClient.GetBlobContainerClient(input.ContainerName);
        var blobClient = containerClient.GetBlobClient(input.BlobName);

        await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Deleted blob for document {DocumentId}", input.DocumentId);
    }
}

/// <summary>
/// Input for DeleteBlobActivity.
/// </summary>
public sealed class DeleteBlobInput
{
    public required string DocumentId { get; init; }
    public required string ContainerName { get; init; }
    public required string BlobName { get; init; }
}

/// <summary>
/// Activity for deleting idempotency records.
/// </summary>
public sealed class DeleteIdempotencyRecordActivity
{
    private readonly IdempotencyService _idempotencyService;
    private readonly ILogger<DeleteIdempotencyRecordActivity> _logger;

    public DeleteIdempotencyRecordActivity(
        IdempotencyService idempotencyService,
        ILogger<DeleteIdempotencyRecordActivity> logger)
    {
        _idempotencyService = idempotencyService;
        _logger = logger;
    }

    [Function(nameof(DeleteIdempotencyRecordActivity))]
    public async Task Run(
        [ActivityTrigger] string contentHash,
        CancellationToken cancellationToken)
    {
        await _idempotencyService.DeleteAsync(contentHash, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Deleted idempotency record for hash {Hash}", contentHash[..8]);
    }
}

/// <summary>
/// Activity for sending SignalR document deleted message.
/// </summary>
public sealed class SendSignalRDeletedActivity
{
    [Function(nameof(SendSignalRDeletedActivity))]
    [SignalROutput(HubName = "ingestion")]
    public DocumentDeletedMessage Run(
        [ActivityTrigger] DocumentDeletedMessage message)
    {
        return message;
    }
}
