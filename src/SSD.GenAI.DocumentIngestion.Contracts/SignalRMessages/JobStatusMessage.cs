// JobStatusMessage - T032
// Real-time status update per data-model.md JobStatusMessage entity

namespace SSD.GenAI.DocumentIngestion.Contracts.SignalRMessages;

using System.Text.Json.Serialization;

/// <summary>
/// Real-time status update pushed to clients via SignalR.
/// Per data-model.md JobStatusMessage entity.
/// </summary>
public sealed class JobStatusMessage
{
    /// <summary>
    /// Processing job ID.
    /// </summary>
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    /// <summary>
    /// Document being processed.
    /// </summary>
    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    /// <summary>
    /// Original filename.
    /// </summary>
    [JsonPropertyName("filename")]
    public string? Filename { get; init; }

    /// <summary>
    /// Current status.
    /// </summary>
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /// <summary>
    /// Current processing stage.
    /// </summary>
    [JsonPropertyName("stage")]
    public string? Stage { get; init; }

    /// <summary>
    /// Percentage complete (0-100).
    /// </summary>
    [JsonPropertyName("progress")]
    public int Progress { get; init; }

    /// <summary>
    /// Chunks processed so far.
    /// </summary>
    [JsonPropertyName("chunkCount")]
    public int ChunkCount { get; init; }

    /// <summary>
    /// Total chunks expected.
    /// </summary>
    [JsonPropertyName("totalChunks")]
    public int TotalChunks { get; init; }

    /// <summary>
    /// Error message if failed.
    /// </summary>
    [JsonPropertyName("errorMessage")]
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Message timestamp (ISO 8601 UTC).
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Message sent when a job starts processing.
/// Per contracts/signalr-messages.md JobStarted.
/// </summary>
public sealed class JobStartedMessage
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    [JsonPropertyName("filename")]
    public required string Filename { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Message sent when processing stage changes.
/// Per contracts/signalr-messages.md StageChanged.
/// </summary>
public sealed class StageChangedMessage
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    [JsonPropertyName("previousStage")]
    public string? PreviousStage { get; init; }

    [JsonPropertyName("currentStage")]
    public required string CurrentStage { get; init; }

    [JsonPropertyName("progress")]
    public int Progress { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Message sent during embedding generation.
/// Per contracts/signalr-messages.md EmbeddingProgress.
/// </summary>
public sealed class EmbeddingProgressMessage
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    [JsonPropertyName("chunksProcessed")]
    public int ChunksProcessed { get; init; }

    [JsonPropertyName("totalChunks")]
    public int TotalChunks { get; init; }

    [JsonPropertyName("progress")]
    public int Progress { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}
