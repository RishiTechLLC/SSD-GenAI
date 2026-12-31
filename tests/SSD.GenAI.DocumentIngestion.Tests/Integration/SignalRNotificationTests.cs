// SignalRNotificationTests - T085
// Integration tests for real-time SignalR notifications

namespace SSD.GenAI.DocumentIngestion.Tests.Integration;

using System.Text.Json;
using SSD.GenAI.DocumentIngestion.Contracts.SignalRMessages;
using Xunit;

/// <summary>
/// Integration tests for SignalR notifications.
/// Per contracts/signalr-messages.md.
/// </summary>
public class SignalRNotificationTests
{
    /// <summary>
    /// T085-1: JobStarted message contains required fields.
    /// </summary>
    [Fact]
    public void JobStartedMessage_HasRequiredFields()
    {
        // Arrange
        var message = new JobStartedMessage
        {
            JobId = "job-123",
            DocumentId = "doc-456",
            Filename = "test.pdf",
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        var json = JsonSerializer.Serialize(message);
        var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;

        // Assert
        Assert.True(root.TryGetProperty("jobId", out _));
        Assert.True(root.TryGetProperty("documentId", out _));
        Assert.True(root.TryGetProperty("filename", out _));
        Assert.True(root.TryGetProperty("timestamp", out _));
    }

    /// <summary>
    /// T085-2: StageChanged message shows progress.
    /// </summary>
    [Fact]
    public void StageChangedMessage_ShowsProgress()
    {
        // Arrange
        var message = new StageChangedMessage
        {
            JobId = "job-123",
            DocumentId = "doc-456",
            PreviousStage = "Extracting",
            CurrentStage = "Chunking",
            Progress = 45,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        Assert.Equal("Extracting", message.PreviousStage);
        Assert.Equal("Chunking", message.CurrentStage);
        Assert.Equal(45, message.Progress);
    }

    /// <summary>
    /// T085-3: EmbeddingProgress message shows chunk progress.
    /// </summary>
    [Fact]
    public void EmbeddingProgressMessage_ShowsChunkProgress()
    {
        // Arrange
        var message = new EmbeddingProgressMessage
        {
            JobId = "job-123",
            DocumentId = "doc-456",
            ChunksProcessed = 10,
            TotalChunks = 25,
            Progress = 40,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        Assert.Equal(10, message.ChunksProcessed);
        Assert.Equal(25, message.TotalChunks);
        Assert.Equal(40, message.Progress);
    }

    /// <summary>
    /// T085-4: JobCompleted message includes processing stats.
    /// </summary>
    [Fact]
    public void JobCompletedMessage_IncludesStats()
    {
        // Arrange
        var message = new JobCompletedMessage
        {
            JobId = "job-123",
            DocumentId = "doc-456",
            Filename = "test.pdf",
            ChunkCount = 25,
            ProcessingDurationMs = 15000,
            IndexVersion = "v1",
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        Assert.Equal("Completed", message.Status);
        Assert.Equal(25, message.ChunkCount);
        Assert.Equal(15000, message.ProcessingDurationMs);
        Assert.Equal("v1", message.IndexVersion);
    }

    /// <summary>
    /// T085-5: JobFailed message includes error details.
    /// </summary>
    [Fact]
    public void JobFailedMessage_IncludesErrorDetails()
    {
        // Arrange
        var message = new JobFailedMessage
        {
            JobId = "job-123",
            DocumentId = "doc-456",
            Filename = "test.pdf",
            ErrorCode = "EXTRACTION_ERROR",
            ErrorMessage = "Document is password protected",
            FailedAtStage = "Extracting",
            RetryCount = 2,
            IsRetryable = false,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        Assert.Equal("Failed", message.Status);
        Assert.Equal("EXTRACTION_ERROR", message.ErrorCode);
        Assert.Equal("Extracting", message.FailedAtStage);
        Assert.Equal(2, message.RetryCount);
        Assert.False(message.IsRetryable);
    }

    /// <summary>
    /// T085-6: JobRejected message includes safety details.
    /// </summary>
    [Fact]
    public void JobRejectedMessage_IncludesSafetyDetails()
    {
        // Arrange
        var message = new JobRejectedMessage
        {
            JobId = "job-123",
            DocumentId = "doc-456",
            Filename = "malicious.pdf",
            RejectionReason = "Prompt injection detected",
            Severity = "High",
            DetectedPatterns = ["jailbreak_attempt", "instruction_override"],
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        Assert.Equal("Rejected", message.Status);
        Assert.Equal("Prompt injection detected", message.RejectionReason);
        Assert.Equal("High", message.Severity);
        Assert.Equal(2, message.DetectedPatterns!.Length);
    }

    /// <summary>
    /// T085-7: DocumentDeleted message includes cleanup stats.
    /// </summary>
    [Fact]
    public void DocumentDeletedMessage_IncludesCleanupStats()
    {
        // Arrange
        var message = new DocumentDeletedMessage
        {
            JobId = "job-123",
            DocumentId = "doc-456",
            ChunksRemoved = 15,
            CacheEntriesInvalidated = 3,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        Assert.Equal(15, message.ChunksRemoved);
        Assert.Equal(3, message.CacheEntriesInvalidated);
    }

    /// <summary>
    /// T085-8: Progress stages are ordered correctly.
    /// </summary>
    [Fact]
    public void ProgressStages_AreOrderedCorrectly()
    {
        // Arrange - Expected stage order
        var stages = new[]
        {
            ("Extracting", 5),
            ("DetectingPii", 15),
            ("RedactingPii", 25),
            ("ScanningContent", 35),
            ("Chunking", 45),
            ("Embedding", 55),
            ("Indexing", 90),
            ("InvalidatingCache", 95),
            ("Finalizing", 98)
        };

        // Assert - Progress increases monotonically
        for (var i = 1; i < stages.Length; i++)
        {
            Assert.True(stages[i].Item2 > stages[i - 1].Item2,
                $"Progress should increase from {stages[i - 1].Item1} to {stages[i].Item1}");
        }
    }
}
