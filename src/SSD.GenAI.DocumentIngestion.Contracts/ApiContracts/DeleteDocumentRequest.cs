// DeleteDocumentRequest - T035
// API request DTOs per contracts/api-endpoints.md

namespace SSD.GenAI.DocumentIngestion.Contracts.ApiContracts;

using System.Text.Json.Serialization;

/// <summary>
/// Response for DELETE /documents/{documentId}.
/// Per contracts/api-endpoints.md.
/// </summary>
public sealed class DeleteDocumentResponse
{
    [JsonPropertyName("jobId")]
    public required string JobId { get; init; }

    [JsonPropertyName("documentId")]
    public required string DocumentId { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }

    [JsonPropertyName("message")]
    public required string Message { get; init; }
}

/// <summary>
/// Request for POST /admin/reindex.
/// Per contracts/api-endpoints.md.
/// </summary>
public sealed class ReindexRequest
{
    [JsonPropertyName("targetIndexVersion")]
    public required string TargetIndexVersion { get; init; }

    [JsonPropertyName("deleteOldIndex")]
    public bool DeleteOldIndex { get; init; }

    [JsonPropertyName("documentFilter")]
    public DocumentFilter? DocumentFilter { get; init; }
}

/// <summary>
/// Filter for selective reindexing.
/// </summary>
public sealed class DocumentFilter
{
    [JsonPropertyName("documentIds")]
    public string[]? DocumentIds { get; init; }

    [JsonPropertyName("uploadedAfter")]
    public DateTimeOffset? UploadedAfter { get; init; }

    [JsonPropertyName("uploadedBefore")]
    public DateTimeOffset? UploadedBefore { get; init; }
}

/// <summary>
/// Response for POST /negotiate (SignalR).
/// Per contracts/api-endpoints.md.
/// </summary>
public sealed class NegotiateResponse
{
    [JsonPropertyName("url")]
    public required string Url { get; init; }

    [JsonPropertyName("accessToken")]
    public required string AccessToken { get; init; }
}
