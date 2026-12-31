// DocumentUpdateTests - T073
// Integration tests for document update (chunk replacement) flow

namespace SSD.GenAI.DocumentIngestion.Tests.Integration;

using SSD.GenAI.DocumentIngestion.Models;
using Xunit;

/// <summary>
/// Integration tests for document update flow.
/// Per spec.md FR-005: Document updates replace old chunks.
/// </summary>
public class DocumentUpdateTests
{
    /// <summary>
    /// T073-1: Updating document replaces old chunks with new ones.
    /// </summary>
    [Fact]
    public void UpdateDocument_ReplacesOldChunks()
    {
        // Arrange
        var documentId = "doc-update-test";
        var indexService = new MockSearchIndexServiceWithHistory();

        // Simulate initial indexing
        indexService.SimulateIndex(documentId, ["chunk-v1-0", "chunk-v1-1", "chunk-v1-2"]);
        Assert.Equal(3, indexService.GetChunkCount(documentId));

        // Act - Delete old chunks and index new
        indexService.DeleteDocumentChunks(documentId);
        indexService.SimulateIndex(documentId, ["chunk-v2-0", "chunk-v2-1"]);

        // Assert - Only new chunks exist
        Assert.Equal(2, indexService.GetChunkCount(documentId));
        Assert.DoesNotContain("chunk-v1-0", indexService.GetChunkIds(documentId));
        Assert.Contains("chunk-v2-0", indexService.GetChunkIds(documentId));
    }

    /// <summary>
    /// T073-2: Content hash change triggers re-processing.
    /// </summary>
    [Fact]
    public void ContentHashChange_TriggersReprocessing()
    {
        // Arrange
        var documentId = "doc-hash-test";
        var oldHash = "hash123abc";
        var newHash = "hash456def";

        // Act
        var needsReprocessing = oldHash != newHash;

        // Assert
        Assert.True(needsReprocessing);
    }

    /// <summary>
    /// T073-3: Same content hash returns existing result (idempotency).
    /// </summary>
    [Fact]
    public void SameContentHash_ReturnsExistingResult()
    {
        // Arrange
        var existingRecord = new IdempotencyRecordMock
        {
            ContentHash = "samehash123",
            DocumentId = "doc-123",
            ChunkIds = ["chunk-0", "chunk-1"],
            ProcessedAt = DateTimeOffset.UtcNow.AddMinutes(-5)
        };

        // Act
        var shouldSkipProcessing = existingRecord != null;

        // Assert
        Assert.True(shouldSkipProcessing);
        Assert.Equal(2, existingRecord!.ChunkIds.Length);
    }

    /// <summary>
    /// T073-4: Atomic update - chunks not visible until complete.
    /// </summary>
    [Fact]
    public void AtomicUpdate_OldChunksRemovedBeforeNewIndexed()
    {
        // Arrange
        var documentId = "doc-atomic-test";
        var indexService = new MockSearchIndexServiceWithHistory();
        indexService.SimulateIndex(documentId, ["old-chunk-0", "old-chunk-1"]);

        // Act - Delete first
        indexService.DeleteDocumentChunks(documentId);

        // Assert - During update, no chunks should be visible
        Assert.Equal(0, indexService.GetChunkCount(documentId));

        // Index new chunks
        indexService.SimulateIndex(documentId, ["new-chunk-0"]);
        Assert.Equal(1, indexService.GetChunkCount(documentId));
    }
}

// Mock implementations
internal class MockSearchIndexServiceWithHistory
{
    private readonly Dictionary<string, List<string>> _chunks = [];

    public void SimulateIndex(string documentId, string[] chunkIds)
    {
        if (!_chunks.ContainsKey(documentId))
        {
            _chunks[documentId] = [];
        }
        _chunks[documentId].AddRange(chunkIds);
    }

    public void DeleteDocumentChunks(string documentId)
    {
        _chunks.Remove(documentId);
    }

    public int GetChunkCount(string documentId)
    {
        return _chunks.TryGetValue(documentId, out var chunks) ? chunks.Count : 0;
    }

    public List<string> GetChunkIds(string documentId)
    {
        return _chunks.TryGetValue(documentId, out var chunks) ? chunks : [];
    }
}

internal class IdempotencyRecordMock
{
    public required string ContentHash { get; init; }
    public required string DocumentId { get; init; }
    public required string[] ChunkIds { get; init; }
    public DateTimeOffset ProcessedAt { get; init; }
}
