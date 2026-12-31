// JobStatus enum is already defined in ProcessingJob.cs (T028)
// This file provides additional status-related types - T031

namespace SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Result of content safety scanning.
/// </summary>
public sealed class ContentSafetyResult
{
    /// <summary>
    /// Whether the content is safe to index.
    /// </summary>
    public bool IsSafe { get; init; }

    /// <summary>
    /// Reason for rejection if not safe.
    /// </summary>
    public string? RejectionReason { get; init; }

    /// <summary>
    /// Severity level (Low, Medium, High).
    /// </summary>
    public string? Severity { get; init; }

    /// <summary>
    /// Detected threat patterns.
    /// </summary>
    public string[]? DetectedPatterns { get; init; }

    /// <summary>
    /// Creates a safe result.
    /// </summary>
    public static ContentSafetyResult Safe() => new() { IsSafe = true };

    /// <summary>
    /// Creates a rejected result.
    /// </summary>
    public static ContentSafetyResult Rejected(
        string reason,
        string severity = "High",
        string[]? patterns = null) => new()
    {
        IsSafe = false,
        RejectionReason = reason,
        Severity = severity,
        DetectedPatterns = patterns
    };
}

/// <summary>
/// Result of PII detection.
/// </summary>
public sealed class PiiDetectionResult
{
    /// <summary>
    /// Whether PII was detected.
    /// </summary>
    public bool HasPii { get; init; }

    /// <summary>
    /// Original text content.
    /// </summary>
    public required string OriginalText { get; init; }

    /// <summary>
    /// Detected PII entities.
    /// </summary>
    public PiiEntity[] Entities { get; init; } = [];
}

/// <summary>
/// Represents a detected PII entity.
/// </summary>
public sealed class PiiEntity
{
    /// <summary>
    /// Category of PII (e.g., PERSON_NAME, SSN, EMAIL).
    /// </summary>
    public required string Category { get; init; }

    /// <summary>
    /// The detected text.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// Start offset in the text.
    /// </summary>
    public int Offset { get; init; }

    /// <summary>
    /// Length of the text.
    /// </summary>
    public int Length { get; init; }

    /// <summary>
    /// Confidence score (0-1).
    /// </summary>
    public double Confidence { get; init; }
}

/// <summary>
/// Result of document processing orchestration.
/// </summary>
public sealed class ProcessingResult
{
    /// <summary>
    /// Whether processing was successful.
    /// </summary>
    public bool IsSuccess { get; init; }

    /// <summary>
    /// Whether the document was rejected.
    /// </summary>
    public bool IsRejected { get; init; }

    /// <summary>
    /// Number of chunks indexed.
    /// </summary>
    public int ChunkCount { get; init; }

    /// <summary>
    /// Error message if failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Error code if failed.
    /// </summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// Rejection reason if rejected.
    /// </summary>
    public string? RejectionReason { get; init; }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    public static ProcessingResult Success(int chunkCount) => new()
    {
        IsSuccess = true,
        ChunkCount = chunkCount
    };

    /// <summary>
    /// Creates a rejected result.
    /// </summary>
    public static ProcessingResult Rejected(string reason) => new()
    {
        IsSuccess = false,
        IsRejected = true,
        RejectionReason = reason
    };

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    public static ProcessingResult Failed(string errorCode, string errorMessage) => new()
    {
        IsSuccess = false,
        ErrorCode = errorCode,
        ErrorMessage = errorMessage
    };
}
