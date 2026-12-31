// ProcessingJob - T028
// Processing job entity per data-model.md with status and stage enums

namespace SSD.GenAI.DocumentIngestion.Models;

using Azure;
using Azure.Data.Tables;

/// <summary>
/// Tracks the lifecycle of document processing.
/// Per data-model.md ProcessingJob entity (Azure Table Storage).
/// </summary>
public sealed class ProcessingJob : ITableEntity
{
    /// <summary>
    /// Document ID prefix (first 8 chars). Required.
    /// </summary>
    public string PartitionKey { get; set; } = string.Empty;

    /// <summary>
    /// Job ID (GUID). Required, unique.
    /// </summary>
    public string RowKey { get; set; } = string.Empty;

    /// <summary>
    /// ETag for optimistic concurrency.
    /// </summary>
    public ETag ETag { get; set; }

    /// <summary>
    /// Timestamp for the entity.
    /// </summary>
    public DateTimeOffset? Timestamp { get; set; }

    /// <summary>
    /// Reference to document. Required.
    /// </summary>
    public string DocumentId { get; set; } = string.Empty;

    /// <summary>
    /// Original filename.
    /// </summary>
    public string Filename { get; set; } = string.Empty;

    /// <summary>
    /// Current processing status.
    /// </summary>
    public string Status { get; set; } = JobStatus.Queued.ToString();

    /// <summary>
    /// Active processing stage.
    /// </summary>
    public string CurrentStage { get; set; } = ProcessingStage.Extracting.ToString();

    /// <summary>
    /// Number of chunks created. >= 0.
    /// </summary>
    public int ChunkCount { get; set; }

    /// <summary>
    /// Total chunks expected (for progress calculation).
    /// </summary>
    public int TotalChunks { get; set; }

    /// <summary>
    /// Error code if failed. Nullable.
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Human-readable error. Nullable.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Number of retry attempts. 0-3.
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Can be auto-retried. Default false.
    /// </summary>
    public bool IsTransientFailure { get; set; }

    /// <summary>
    /// Document content hash. For idempotency.
    /// </summary>
    public string? ContentHash { get; set; }

    /// <summary>
    /// Target index version. "v1", "v2", etc.
    /// </summary>
    public string IndexVersion { get; set; } = "v1";

    /// <summary>
    /// Job creation time. UTC.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Processing start time. Nullable, UTC.
    /// </summary>
    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>
    /// Processing end time. Nullable, UTC.
    /// </summary>
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>
    /// OpenTelemetry trace ID. 32 hex chars.
    /// </summary>
    public string? TraceId { get; set; }

    /// <summary>
    /// Gets the job ID (alias for RowKey).
    /// </summary>
    public string JobId => RowKey;

    /// <summary>
    /// Gets the typed status enum.
    /// </summary>
    public JobStatus GetStatus() =>
        Enum.TryParse<JobStatus>(Status, out var status) ? status : JobStatus.Queued;

    /// <summary>
    /// Gets the typed stage enum.
    /// </summary>
    public ProcessingStage GetCurrentStage() =>
        Enum.TryParse<ProcessingStage>(CurrentStage, out var stage) ? stage : ProcessingStage.Extracting;

    /// <summary>
    /// Sets the status.
    /// </summary>
    public void SetStatus(JobStatus status) => Status = status.ToString();

    /// <summary>
    /// Sets the current stage.
    /// </summary>
    public void SetCurrentStage(ProcessingStage stage) => CurrentStage = stage.ToString();

    /// <summary>
    /// Gets the processing duration in milliseconds.
    /// </summary>
    public long? ProcessingDurationMs =>
        StartedAt.HasValue && CompletedAt.HasValue
            ? (long)(CompletedAt.Value - StartedAt.Value).TotalMilliseconds
            : null;

    /// <summary>
    /// Gets the progress percentage (0-100).
    /// </summary>
    public int Progress => GetCurrentStage() switch
    {
        ProcessingStage.Extracting => 5,
        ProcessingStage.DetectingPii => 15,
        ProcessingStage.RedactingPii => 22,
        ProcessingStage.ScanningContent => 30,
        ProcessingStage.Chunking => 40,
        ProcessingStage.Embedding when TotalChunks > 0 => 45 + (int)(40.0 * ChunkCount / TotalChunks),
        ProcessingStage.Embedding => 65,
        ProcessingStage.Indexing => 90,
        ProcessingStage.InvalidatingCache => 96,
        ProcessingStage.Finalizing => 99,
        _ => 0
    };

    /// <summary>
    /// Creates a new processing job.
    /// </summary>
    public static ProcessingJob Create(string documentId, string filename, string? traceId = null)
    {
        var jobId = Guid.NewGuid().ToString();
        return new ProcessingJob
        {
            PartitionKey = documentId.Length >= 8 ? documentId[..8] : documentId,
            RowKey = jobId,
            DocumentId = documentId,
            Filename = filename,
            Status = JobStatus.Queued.ToString(),
            CurrentStage = ProcessingStage.Extracting.ToString(),
            CreatedAt = DateTimeOffset.UtcNow,
            TraceId = traceId
        };
    }
}

/// <summary>
/// Processing job status values per data-model.md.
/// </summary>
public enum JobStatus
{
    /// <summary>Job created, waiting to start.</summary>
    Queued,

    /// <summary>Actively processing.</summary>
    Processing,

    /// <summary>Successfully indexed.</summary>
    Completed,

    /// <summary>Permanent failure.</summary>
    Failed,

    /// <summary>Content safety violation.</summary>
    Rejected
}

/// <summary>
/// Processing stage values per data-model.md.
/// </summary>
public enum ProcessingStage
{
    /// <summary>Text extraction in progress.</summary>
    Extracting,

    /// <summary>PII detection running.</summary>
    DetectingPii,

    /// <summary>PII redaction in progress.</summary>
    RedactingPii,

    /// <summary>Prompt shield scan.</summary>
    ScanningContent,

    /// <summary>Text chunking.</summary>
    Chunking,

    /// <summary>Generating embeddings (fan-out).</summary>
    Embedding,

    /// <summary>Writing to search index.</summary>
    Indexing,

    /// <summary>Cache cleanup.</summary>
    InvalidatingCache,

    /// <summary>Completing job.</summary>
    Finalizing
}
