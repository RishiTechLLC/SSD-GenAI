// JobCompletedMessage - T033
// Job completion messages per contracts/signalr-messages.md

namespace SSD.GenAI.DocumentIngestion.Contracts.SignalRMessages;

using System.Text.Json.Serialization;

/// <summary>
/// Message sent when processing finishes successfully.
/// Per contracts/signalr-messages.md JobCompleted.
/// </summary>
public sealed class JobCompletedMessage
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    [JsonPropertyName("filename")]
    public required string Filename { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = "Completed";

    [JsonPropertyName("chunkCount")]
    public int ChunkCount { get; init; }

    [JsonPropertyName("processingDurationMs")]
    public long ProcessingDurationMs { get; init; }

    [JsonPropertyName("indexVersion")]
    public required string IndexVersion { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Message sent when processing fails.
/// Per contracts/signalr-messages.md JobFailed.
/// </summary>
public sealed class JobFailedMessage
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    [JsonPropertyName("filename")]
    public required string Filename { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = "Failed";

    [JsonPropertyName("errorCode")]
    public required string ErrorCode { get; init; }

    [JsonPropertyName("errorMessage")]
    public required string ErrorMessage { get; init; }

    [JsonPropertyName("failedAtStage")]
    public required string FailedAtStage { get; init; }

    [JsonPropertyName("retryCount")]
    public int RetryCount { get; init; }

    [JsonPropertyName("isRetryable")]
    public bool IsRetryable { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Message sent when content safety blocks the document.
/// Per contracts/signalr-messages.md JobRejected.
/// </summary>
public sealed class JobRejectedMessage
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    [JsonPropertyName("filename")]
    public required string Filename { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = "Rejected";

    [JsonPropertyName("rejectionReason")]
    public required string RejectionReason { get; init; }

    [JsonPropertyName("severity")]
    public required string Severity { get; init; }

    [JsonPropertyName("detectedPatterns")]
    public string[]? DetectedPatterns { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Message sent when document deletion completes.
/// Per contracts/signalr-messages.md DocumentDeleted.
/// </summary>
public sealed class DocumentDeletedMessage
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    [JsonPropertyName("chunksRemoved")]
    public int ChunksRemoved { get; init; }

    [JsonPropertyName("cacheEntriesInvalidated")]
    public int CacheEntriesInvalidated { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}
