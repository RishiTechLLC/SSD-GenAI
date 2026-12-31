// JobStatusResponse - T034
// API response DTOs per contracts/api-endpoints.md

namespace SSD.GenAI.DocumentIngestion.Contracts.ApiContracts;

using System.Text.Json.Serialization;

/// <summary>
/// Response for GET /jobs/{jobId}.
/// Per contracts/api-endpoints.md.
/// </summary>
public sealed class JobStatusResponse
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    [JsonPropertyName("filename")]
    public required string Filename { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }

    [JsonPropertyName("stage")]
    public string? Stage { get; init; }

    [JsonPropertyName("progress")]
    public int Progress { get; init; }

    [JsonPropertyName("chunkCount")]
    public int? ChunkCount { get; init; }

    [JsonPropertyName("totalChunks")]
    public int? TotalChunks { get; init; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; init; }

    [JsonPropertyName("startedAt")]
    public DateTimeOffset? StartedAt { get; init; }

    [JsonPropertyName("completedAt")]
    public DateTimeOffset? CompletedAt { get; init; }

    [JsonPropertyName("errorMessage")]
    public string? ErrorMessage { get; init; }

    [JsonPropertyName("traceId")]
    public string? TraceId { get; init; }
}

/// <summary>
/// Response for POST /admin/reindex.
/// Per contracts/api-endpoints.md.
/// </summary>
public sealed class ReindexResponse
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("targetIndex")]
    public required string TargetIndex { get; init; }

    [JsonPropertyName("currentAlias")]
    public required string CurrentAlias { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }

    [JsonPropertyName("estimatedDocuments")]
    public int EstimatedDocuments { get; init; }

    [JsonPropertyName("message")]
    public required string Message { get; init; }
}

/// <summary>
/// Response for GET /admin/index/health.
/// Per contracts/api-endpoints.md.
/// </summary>
public sealed class IndexHealthResponse
{
    [JsonPropertyName("currentAlias")]
    public required string CurrentAlias { get; init; }

    [JsonPropertyName("currentIndex")]
    public required string CurrentIndex { get; init; }

    [JsonPropertyName("documentCount")]
    public long DocumentCount { get; init; }

    [JsonPropertyName("chunkCount")]
    public long ChunkCount { get; init; }

    [JsonPropertyName("indexSizeBytes")]
    public long IndexSizeBytes { get; init; }

    [JsonPropertyName("lastUpdated")]
    public DateTimeOffset? LastUpdated { get; init; }

    [JsonPropertyName("vectorDimensions")]
    public int VectorDimensions { get; init; }

    [JsonPropertyName("replicaCount")]
    public int ReplicaCount { get; init; }

    [JsonPropertyName("partitionCount")]
    public int PartitionCount { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }
}

/// <summary>
/// Standard error response.
/// Per contracts/api-endpoints.md.
/// </summary>
public sealed class ErrorResponse
{
    [JsonPropertyName("error")]
    public required string Error { get; init; }

    [JsonPropertyName("message")]
    public required string Message { get; init; }

    [JsonPropertyName("details")]
    public Dictionary<string, string>? Details { get; init; }

    [JsonPropertyName("traceId")]
    public string? TraceId { get; init; }

    public static ErrorResponse NotFound(string resourceType, string resourceId) => new()
    {
        Error = $"{resourceType}NotFound",
        Message = $"No {resourceType.ToLowerInvariant()} found with ID: {resourceId}"
    };

    public static ErrorResponse Unauthorized() => new()
    {
        Error = "Unauthorized",
        Message = "Missing or invalid token"
    };

    public static ErrorResponse Forbidden() => new()
    {
        Error = "Forbidden",
        Message = "Insufficient permissions"
    };

    public static ErrorResponse ValidationError(string message, Dictionary<string, string>? details = null) => new()
    {
        Error = "ValidationError",
        Message = message,
        Details = details
    };

    public static ErrorResponse Conflict(string message) => new()
    {
        Error = "Conflict",
        Message = message
    };

    public static ErrorResponse InternalError(string? traceId = null) => new()
    {
        Error = "InternalError",
        Message = "An unexpected error occurred",
        TraceId = traceId
    };
}
