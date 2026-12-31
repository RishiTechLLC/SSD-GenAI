// DocumentProcessingOrchestration - T065
// Durable Functions orchestration with fan-out/fan-in per research.md section 6

namespace SSD.GenAI.DocumentIngestion.Orchestrations;

using System.Diagnostics;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Contracts.SignalRMessages;
using SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Orchestrates the full document processing pipeline.
/// Per research.md section 6: Fan-out/fan-in with Durable Functions.
/// </summary>
public sealed class DocumentProcessingOrchestration
{
    private readonly ILogger<DocumentProcessingOrchestration> _logger;

    public DocumentProcessingOrchestration(ILogger<DocumentProcessingOrchestration> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(DocumentProcessingOrchestration))]
    public async Task<ProcessingResult> Run(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<OrchestrationInput>()
            ?? throw new InvalidOperationException("Orchestration input is required");

        var jobId = context.InstanceId;
        var documentId = input.DocumentId;
        var stopwatch = Stopwatch.StartNew();

        // Log replay-safe
        if (!context.IsReplaying)
        {
            _logger.LogInformation(
                "Starting document processing orchestration for {DocumentId}, job {JobId}",
                documentId,
                jobId);
        }

        try
        {
            // Stage 1: Extract text
            await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "Extracting", 5);

            var extractResult = await context.CallActivityAsync<ExtractTextResult>(
                nameof(ExtractTextActivity),
                new ExtractTextInput
                {
                    DocumentId = documentId,
                    ContainerName = input.ContainerName,
                    BlobName = input.BlobName,
                    Metadata = input.Metadata
                });

            // Handle empty content
            if (string.IsNullOrWhiteSpace(extractResult.Content))
            {
                return ProcessingResult.Failed("EMPTY_CONTENT", "Document contains no extractable text");
            }

            // Stage 2: Detect PII
            await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "DetectingPii", 15);

            var piiResult = await context.CallActivityAsync<PiiDetectionResult>(
                nameof(DetectPiiActivity),
                new DetectPiiInput
                {
                    DocumentId = documentId,
                    Text = extractResult.Content
                });

            // Stage 3: Redact PII
            await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "RedactingPii", 25);

            var redactedText = await context.CallActivityAsync<string>(
                nameof(RedactPiiActivity),
                new RedactPiiInput
                {
                    DocumentId = documentId,
                    DetectionResult = piiResult
                });

            // Stage 4: Content safety scan - T072
            await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "ScanningContent", 35);

            var safetyResult = await context.CallActivityAsync<ContentSafetyResult>(
                nameof(ScanContentSafetyActivity),
                new ScanContentInput
                {
                    DocumentId = documentId,
                    Text = redactedText
                });

            // Reject document if content safety scan fails
            if (!safetyResult.IsSafe)
            {
                await SendRejectionAsync(context, jobId, documentId, input.Filename, safetyResult);
                TelemetryConfiguration.RecordSafetyRejection(documentId, safetyResult.RejectionReason ?? "content_safety");
                return ProcessingResult.Rejected(safetyResult.RejectionReason ?? "Content safety violation");
            }

            // Stage 5: Chunk text
            await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "Chunking", 45);

            var chunks = await context.CallActivityAsync<IReadOnlyList<TextChunk>>(
                nameof(ChunkTextActivity),
                new ChunkTextInput
                {
                    DocumentId = documentId,
                    Text = redactedText,
                    IndexVersion = input.IndexVersion,
                    ContentHash = extractResult.ContentHash,
                    AllowedRoles = input.Metadata.AllowedRoles
                });

            if (chunks.Count == 0)
            {
                return ProcessingResult.Failed("NO_CHUNKS", "Document produced no indexable chunks");
            }

            // Stage 6: Generate embeddings (fan-out)
            await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "Embedding", 55);

            // Use batch processing for efficiency (up to 16 at a time per research.md)
            const int batchSize = 16;
            var embeddedChunks = new List<EmbeddedChunk>();

            for (var i = 0; i < chunks.Count; i += batchSize)
            {
                var batch = chunks.Skip(i).Take(batchSize).ToList();

                var batchResults = await context.CallActivityAsync<IReadOnlyList<EmbeddedChunk>>(
                    nameof(GenerateEmbeddingsBatchActivity),
                    batch);

                embeddedChunks.AddRange(batchResults);

                // Update progress
                var progress = 55 + (int)(30.0 * (i + batch.Count) / chunks.Count);
                await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "Embedding", progress, embeddedChunks.Count, chunks.Count);
            }

            // Stage 7: Index chunks (fan-in)
            await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "Indexing", 90);

            var indexResult = await context.CallActivityAsync<IndexChunksResult>(
                nameof(IndexChunksActivity),
                new IndexChunksInput
                {
                    DocumentId = documentId,
                    Chunks = embeddedChunks
                });

            // Stage 8: Cache invalidation (placeholder - implemented in Phase 7)
            await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "InvalidatingCache", 95);

            // TODO: T089 - Add cache invalidation activity

            // Stage 9: Finalize
            await SendStatusUpdateAsync(context, jobId, documentId, input.Filename, "Processing", "Finalizing", 98);

            stopwatch.Stop();

            // Send completion notification
            await SendCompletionAsync(context, jobId, documentId, input.Filename, indexResult.ChunkCount, stopwatch.ElapsedMilliseconds, input.IndexVersion);

            if (!context.IsReplaying)
            {
                _logger.LogInformation(
                    "Document processing completed for {DocumentId}, {ChunkCount} chunks indexed in {DurationMs}ms",
                    documentId,
                    indexResult.ChunkCount,
                    stopwatch.ElapsedMilliseconds);

                TelemetryConfiguration.RecordProcessingDuration(stopwatch.ElapsedMilliseconds, documentId, "Completed");
            }

            return ProcessingResult.Success(indexResult.ChunkCount);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            // T102: Classify error type for appropriate handling
            var errorClass = ErrorClassification.Classify(ex);
            var errorCode = errorClass.Category.ToUpperInvariant();
            var currentStage = GetCurrentStage(ex);

            if (!context.IsReplaying)
            {
                _logger.LogError(
                    ex,
                    "Document processing failed for {DocumentId}. ErrorType: {ErrorType}, Category: {Category}, Stage: {Stage}",
                    documentId,
                    errorClass.Type,
                    errorClass.Category,
                    currentStage);

                TelemetryConfiguration.RecordProcessingDuration(stopwatch.ElapsedMilliseconds, documentId, "Failed");
                TelemetryConfiguration.RecordDocumentProcessed(documentId, $"Failed_{errorClass.Category}");
            }

            await SendFailureAsync(context, jobId, documentId, input.Filename, errorCode, errorClass.Description, currentStage);

            return ProcessingResult.Failed(errorCode, errorClass.Description);
        }
    }

    private static Task SendStatusUpdateAsync(
        TaskOrchestrationContext context,
        string jobId,
        string documentId,
        string filename,
        string status,
        string stage,
        int progress,
        int chunkCount = 0,
        int totalChunks = 0)
    {
        var message = new JobStatusMessage
        {
            JobId = jobId,
            DocumentId = documentId,
            Filename = filename,
            Status = status,
            Stage = stage,
            Progress = progress,
            ChunkCount = chunkCount,
            TotalChunks = totalChunks,
            Timestamp = context.CurrentUtcDateTime
        };

        return context.CallActivityAsync(nameof(SendSignalRMessageActivity), message);
    }

    private static Task SendCompletionAsync(
        TaskOrchestrationContext context,
        string jobId,
        string documentId,
        string filename,
        int chunkCount,
        long durationMs,
        string indexVersion)
    {
        var message = new JobCompletedMessage
        {
            JobId = jobId,
            DocumentId = documentId,
            Filename = filename,
            ChunkCount = chunkCount,
            ProcessingDurationMs = durationMs,
            IndexVersion = indexVersion,
            Timestamp = context.CurrentUtcDateTime
        };

        return context.CallActivityAsync(nameof(SendSignalRCompletionActivity), message);
    }

    private static Task SendFailureAsync(
        TaskOrchestrationContext context,
        string jobId,
        string documentId,
        string filename,
        string errorCode,
        string errorMessage,
        string failedAtStage)
    {
        var message = new JobFailedMessage
        {
            JobId = jobId,
            DocumentId = documentId,
            Filename = filename,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage,
            FailedAtStage = failedAtStage,
            Timestamp = context.CurrentUtcDateTime
        };

        return context.CallActivityAsync(nameof(SendSignalRFailureActivity), message);
    }

    private static Task SendRejectionAsync(
        TaskOrchestrationContext context,
        string jobId,
        string documentId,
        string filename,
        ContentSafetyResult safetyResult)
    {
        var message = new JobRejectedMessage
        {
            JobId = jobId,
            DocumentId = documentId,
            Filename = filename,
            RejectionReason = safetyResult.RejectionReason ?? "Content safety violation",
            Severity = safetyResult.Severity ?? "High",
            DetectedPatterns = safetyResult.DetectedPatterns,
            Timestamp = context.CurrentUtcDateTime
        };

        return context.CallActivityAsync(nameof(SendSignalRRejectionActivity), message);
    }

    /// <summary>
    /// T102: Determines the stage where an exception occurred based on exception type/message.
    /// </summary>
    private static string GetCurrentStage(Exception ex)
    {
        var message = ex.Message.ToLowerInvariant();
        var exType = ex.GetType().Name;

        return (message, exType) switch
        {
            _ when message.Contains("extract") || exType.Contains("DocumentExtraction") => "Extracting",
            _ when message.Contains("pii") => "DetectingPii",
            _ when message.Contains("redact") => "RedactingPii",
            _ when message.Contains("safety") || message.Contains("content") => "ScanningContent",
            _ when message.Contains("chunk") => "Chunking",
            _ when message.Contains("embed") => "Embedding",
            _ when message.Contains("index") => "Indexing",
            _ when message.Contains("cache") => "InvalidatingCache",
            _ => "Unknown"
        };
    }
}

/// <summary>
/// Input for DocumentProcessingOrchestration.
/// </summary>
public sealed class OrchestrationInput
{
    public required string DocumentId { get; init; }
    public required string ContainerName { get; init; }
    public required string BlobName { get; init; }
    public required string Filename { get; init; }
    public required string IndexVersion { get; init; }
    public required DocumentMetadata Metadata { get; init; }
}

/// <summary>
/// Activity for sending SignalR status updates.
/// </summary>
public sealed class SendSignalRMessageActivity
{
    [Function(nameof(SendSignalRMessageActivity))]
    [SignalROutput(HubName = "ingestion")]
    public JobStatusMessage Run(
        [ActivityTrigger] JobStatusMessage message)
    {
        return message;
    }
}

/// <summary>
/// Activity for sending SignalR completion messages.
/// </summary>
public sealed class SendSignalRCompletionActivity
{
    [Function(nameof(SendSignalRCompletionActivity))]
    [SignalROutput(HubName = "ingestion")]
    public JobCompletedMessage Run(
        [ActivityTrigger] JobCompletedMessage message)
    {
        return message;
    }
}

/// <summary>
/// Activity for sending SignalR failure messages.
/// </summary>
public sealed class SendSignalRFailureActivity
{
    [Function(nameof(SendSignalRFailureActivity))]
    [SignalROutput(HubName = "ingestion")]
    public JobFailedMessage Run(
        [ActivityTrigger] JobFailedMessage message)
    {
        return message;
    }
}

/// <summary>
/// Activity for sending SignalR rejection messages.
/// Per spec.md FR-012: Prompt injection rejection notification.
/// </summary>
public sealed class SendSignalRRejectionActivity
{
    [Function(nameof(SendSignalRRejectionActivity))]
    [SignalROutput(HubName = "ingestion")]
    public JobRejectedMessage Run(
        [ActivityTrigger] JobRejectedMessage message)
    {
        return message;
    }
}
