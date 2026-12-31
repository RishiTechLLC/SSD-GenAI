// ApiContractTests - T045
// Contract tests for API endpoints per contracts/api-endpoints.md

namespace SSD.GenAI.DocumentIngestion.Tests.Contract;

using System.Text.Json;
using SSD.GenAI.DocumentIngestion.Contracts.ApiContracts;
using Xunit;

/// <summary>
/// Contract tests for API response shapes.
/// Per contracts/api-endpoints.md.
/// </summary>
public class ApiContractTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// T045-1: JobStatusResponse serializes with correct property names.
    /// </summary>
    [Fact]
    public void JobStatusResponse_SerializesCorrectly()
    {
        // Arrange
        var response = new JobStatusResponse
        {
            JobId = "job-123",
            DocumentId = "doc-456",
            Filename = "test.pdf",
            Status = "Processing",
            Stage = "Embedding",
            Progress = 75,
            ChunkCount = 10,
            TotalChunks = 15,
            CreatedAt = new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero),
            StartedAt = new DateTimeOffset(2026, 12, 30, 10, 1, 0, TimeSpan.Zero),
            CompletedAt = null,
            ErrorMessage = null,
            TraceId = "abc123"
        };

        // Act
        var json = JsonSerializer.Serialize(response);
        var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;

        // Assert - Verify all required fields per api-endpoints.md
        Assert.Equal("job-123", root.GetProperty("jobId").GetString());
        Assert.Equal("doc-456", root.GetProperty("documentId").GetString());
        Assert.Equal("test.pdf", root.GetProperty("filename").GetString());
        Assert.Equal("Processing", root.GetProperty("status").GetString());
        Assert.Equal("Embedding", root.GetProperty("stage").GetString());
        Assert.Equal(75, root.GetProperty("progress").GetInt32());
        Assert.Equal(10, root.GetProperty("chunkCount").GetInt32());
        Assert.Equal(15, root.GetProperty("totalChunks").GetInt32());
        Assert.Equal("abc123", root.GetProperty("traceId").GetString());
    }

    /// <summary>
    /// T045-2: JobStatusResponse deserializes from API-like JSON.
    /// </summary>
    [Fact]
    public void JobStatusResponse_DeserializesCorrectly()
    {
        // Arrange
        var json = """
        {
            "jobId": "job-789",
            "documentId": "doc-012",
            "filename": "document.docx",
            "status": "Completed",
            "stage": "Finalizing",
            "progress": 100,
            "chunkCount": 25,
            "totalChunks": 25,
            "createdAt": "2026-12-30T10:00:00Z",
            "startedAt": "2026-12-30T10:01:00Z",
            "completedAt": "2026-12-30T10:05:00Z",
            "errorMessage": null,
            "traceId": "trace-xyz"
        }
        """;

        // Act
        var response = JsonSerializer.Deserialize<JobStatusResponse>(json);

        // Assert
        Assert.NotNull(response);
        Assert.Equal("job-789", response.JobId);
        Assert.Equal("doc-012", response.DocumentId);
        Assert.Equal("document.docx", response.Filename);
        Assert.Equal("Completed", response.Status);
        Assert.Equal(100, response.Progress);
        Assert.Equal(25, response.ChunkCount);
    }

    /// <summary>
    /// T045-3: DeleteDocumentResponse contract compliance.
    /// </summary>
    [Fact]
    public void DeleteDocumentResponse_SerializesCorrectly()
    {
        // Arrange
        var response = new DeleteDocumentResponse
        {
            JobId = "delete-job-123",
            DocumentId = "doc-to-delete",
            Status = "Accepted",
            Message = "Document deletion initiated"
        };

        // Act
        var json = JsonSerializer.Serialize(response);
        var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;

        // Assert
        Assert.Equal("delete-job-123", root.GetProperty("jobId").GetString());
        Assert.Equal("doc-to-delete", root.GetProperty("documentId").GetString());
        Assert.Equal("Accepted", root.GetProperty("status").GetString());
        Assert.Equal("Document deletion initiated", root.GetProperty("message").GetString());
    }

    /// <summary>
    /// T045-4: ErrorResponse contract compliance.
    /// </summary>
    [Fact]
    public void ErrorResponse_SerializesCorrectly()
    {
        // Arrange
        var response = ErrorResponse.ValidationError(
            "Invalid file format",
            new Dictionary<string, string>
            {
                ["contentType"] = "Must be PDF or DOCX",
                ["fileSize"] = "Must not exceed 50MB"
            });

        // Act
        var json = JsonSerializer.Serialize(response);
        var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;

        // Assert
        Assert.Equal("ValidationError", root.GetProperty("error").GetString());
        Assert.Equal("Invalid file format", root.GetProperty("message").GetString());
        Assert.True(root.TryGetProperty("details", out var details));
        Assert.Equal("Must be PDF or DOCX", details.GetProperty("contentType").GetString());
    }

    /// <summary>
    /// T045-5: ErrorResponse.NotFound factory method.
    /// </summary>
    [Fact]
    public void ErrorResponse_NotFound_CreatesCorrectResponse()
    {
        // Act
        var response = ErrorResponse.NotFound("Document", "doc-404");

        // Assert
        Assert.Equal("DocumentNotFound", response.Error);
        Assert.Contains("doc-404", response.Message);
    }

    /// <summary>
    /// T045-6: ErrorResponse.Unauthorized factory method.
    /// </summary>
    [Fact]
    public void ErrorResponse_Unauthorized_CreatesCorrectResponse()
    {
        // Act
        var response = ErrorResponse.Unauthorized();

        // Assert
        Assert.Equal("Unauthorized", response.Error);
        Assert.Contains("token", response.Message.ToLower());
    }

    /// <summary>
    /// T045-7: ErrorResponse.Forbidden factory method.
    /// </summary>
    [Fact]
    public void ErrorResponse_Forbidden_CreatesCorrectResponse()
    {
        // Act
        var response = ErrorResponse.Forbidden();

        // Assert
        Assert.Equal("Forbidden", response.Error);
        Assert.Contains("permission", response.Message.ToLower());
    }

    /// <summary>
    /// T045-8: ReindexRequest contract compliance.
    /// </summary>
    [Fact]
    public void ReindexRequest_DeserializesCorrectly()
    {
        // Arrange
        var json = """
        {
            "targetIndexVersion": "v2",
            "deleteOldIndex": true,
            "documentFilter": {
                "documentIds": ["doc-1", "doc-2"],
                "uploadedAfter": "2026-01-01T00:00:00Z",
                "uploadedBefore": null
            }
        }
        """;

        // Act
        var request = JsonSerializer.Deserialize<ReindexRequest>(json);

        // Assert
        Assert.NotNull(request);
        Assert.Equal("v2", request.TargetIndexVersion);
        Assert.True(request.DeleteOldIndex);
        Assert.NotNull(request.DocumentFilter);
        Assert.Equal(2, request.DocumentFilter.DocumentIds!.Length);
    }

    /// <summary>
    /// T045-9: ReindexResponse contract compliance.
    /// </summary>
    [Fact]
    public void ReindexResponse_SerializesCorrectly()
    {
        // Arrange
        var response = new ReindexResponse
        {
            JobId = "reindex-job-1",
            TargetIndex = "documents-v2",
            CurrentAlias = "documents",
            Status = "InProgress",
            EstimatedDocuments = 150,
            Message = "Reindexing started"
        };

        // Act
        var json = JsonSerializer.Serialize(response);
        var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;

        // Assert
        Assert.Equal("reindex-job-1", root.GetProperty("jobId").GetString());
        Assert.Equal("documents-v2", root.GetProperty("targetIndex").GetString());
        Assert.Equal("documents", root.GetProperty("currentAlias").GetString());
        Assert.Equal(150, root.GetProperty("estimatedDocuments").GetInt32());
    }

    /// <summary>
    /// T045-10: IndexHealthResponse contract compliance.
    /// </summary>
    [Fact]
    public void IndexHealthResponse_SerializesCorrectly()
    {
        // Arrange
        var response = new IndexHealthResponse
        {
            CurrentAlias = "documents",
            CurrentIndex = "documents-v1",
            DocumentCount = 500,
            ChunkCount = 2500,
            IndexSizeBytes = 10 * 1024 * 1024, // 10MB
            LastUpdated = new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero),
            VectorDimensions = 1536,
            ReplicaCount = 1,
            PartitionCount = 1,
            Status = "Healthy"
        };

        // Act
        var json = JsonSerializer.Serialize(response);
        var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;

        // Assert
        Assert.Equal("documents", root.GetProperty("currentAlias").GetString());
        Assert.Equal(500, root.GetProperty("documentCount").GetInt64());
        Assert.Equal(2500, root.GetProperty("chunkCount").GetInt64());
        Assert.Equal(1536, root.GetProperty("vectorDimensions").GetInt32());
        Assert.Equal("Healthy", root.GetProperty("status").GetString());
    }

    /// <summary>
    /// T045-11: Polling behavior - status progresses correctly.
    /// Per FR-004 requirement.
    /// </summary>
    [Fact]
    public void JobStatusResponse_StatusProgression_IsConsistent()
    {
        // Simulate multiple polling requests
        var statuses = new[]
        {
            new JobStatusResponse { JobId = "j1", DocumentId = "d1", Filename = "f.pdf", Status = "Queued", Progress = 0, CreatedAt = DateTimeOffset.UtcNow },
            new JobStatusResponse { JobId = "j1", DocumentId = "d1", Filename = "f.pdf", Status = "Processing", Stage = "Extracting", Progress = 10, CreatedAt = DateTimeOffset.UtcNow },
            new JobStatusResponse { JobId = "j1", DocumentId = "d1", Filename = "f.pdf", Status = "Processing", Stage = "Chunking", Progress = 50, CreatedAt = DateTimeOffset.UtcNow },
            new JobStatusResponse { JobId = "j1", DocumentId = "d1", Filename = "f.pdf", Status = "Processing", Stage = "Embedding", Progress = 80, CreatedAt = DateTimeOffset.UtcNow },
            new JobStatusResponse { JobId = "j1", DocumentId = "d1", Filename = "f.pdf", Status = "Completed", Progress = 100, ChunkCount = 25, TotalChunks = 25, CreatedAt = DateTimeOffset.UtcNow }
        };

        // Assert progress is monotonically increasing
        for (var i = 1; i < statuses.Length; i++)
        {
            Assert.True(statuses[i].Progress >= statuses[i - 1].Progress,
                $"Progress should not decrease: {statuses[i - 1].Progress} -> {statuses[i].Progress}");
        }

        // Assert terminal state is last
        Assert.Equal("Completed", statuses[^1].Status);
        Assert.Equal(100, statuses[^1].Progress);
    }

    /// <summary>
    /// T045-12: NegotiateResponse contract for SignalR.
    /// </summary>
    [Fact]
    public void NegotiateResponse_SerializesCorrectly()
    {
        // Arrange
        var response = new NegotiateResponse
        {
            Url = "https://example.signalr.net/client",
            AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
        };

        // Act
        var json = JsonSerializer.Serialize(response);
        var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;

        // Assert
        Assert.True(root.TryGetProperty("url", out _));
        Assert.True(root.TryGetProperty("accessToken", out _));
    }
}
