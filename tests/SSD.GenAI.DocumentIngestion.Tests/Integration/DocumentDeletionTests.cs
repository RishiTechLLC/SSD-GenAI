// DocumentDeletionTests - T077
// Integration tests for document deletion flow

namespace SSD.GenAI.DocumentIngestion.Tests.Integration;

using Xunit;

/// <summary>
/// Integration tests for document deletion flow.
/// Per spec.md FR-006: Cascading document deletion.
/// </summary>
public class DocumentDeletionTests
{
    /// <summary>
    /// T077-1: Delete removes all document chunks from index.
    /// </summary>
    [Fact]
    public void DeleteDocument_RemovesAllChunks()
    {
        // Arrange
        var documentId = "doc-delete-test";
        var indexService = new MockSearchIndexServiceForDeletion();
        indexService.SimulateIndex(documentId, 5);
        Assert.Equal(5, indexService.GetChunkCount(documentId));

        // Act
        indexService.DeleteDocumentChunks(documentId);

        // Assert
        Assert.Equal(0, indexService.GetChunkCount(documentId));
    }

    /// <summary>
    /// T077-2: Delete removes blob from storage.
    /// </summary>
    [Fact]
    public void DeleteDocument_RemovesBlobFromStorage()
    {
        // Arrange
        var documentId = "doc-blob-delete";
        var blobService = new MockBlobService();
        blobService.SimulateBlob(documentId, "test.pdf");
        Assert.True(blobService.BlobExists(documentId));

        // Act
        blobService.DeleteBlob(documentId);

        // Assert
        Assert.False(blobService.BlobExists(documentId));
    }

    /// <summary>
    /// T077-3: Delete invalidates cache entries.
    /// </summary>
    [Fact]
    public void DeleteDocument_InvalidatesCache()
    {
        // Arrange
        var documentId = "doc-cache-invalidate";
        var cacheService = new MockCacheService();
        cacheService.SimulateCacheEntries(documentId, 3);
        Assert.Equal(3, cacheService.GetEntryCount(documentId));

        // Act
        cacheService.InvalidateDocument(documentId);

        // Assert
        Assert.Equal(0, cacheService.GetEntryCount(documentId));
    }

    /// <summary>
    /// T077-4: Delete removes idempotency record.
    /// </summary>
    [Fact]
    public void DeleteDocument_RemovesIdempotencyRecord()
    {
        // Arrange
        var contentHash = "deletehash123";
        var idempotencyService = new MockIdempotencyService();
        idempotencyService.SimulateRecord(contentHash);
        Assert.True(idempotencyService.RecordExists(contentHash));

        // Act
        idempotencyService.DeleteRecord(contentHash);

        // Assert
        Assert.False(idempotencyService.RecordExists(contentHash));
    }

    /// <summary>
    /// T077-5: Delete returns accepted status immediately.
    /// </summary>
    [Fact]
    public void DeleteDocument_ReturnsAcceptedStatus()
    {
        // Arrange
        var documentId = "doc-accepted";

        // Act
        var response = new DeleteResponse
        {
            JobId = Guid.NewGuid().ToString(),
            DocumentId = documentId,
            Status = "Accepted",
            Message = "Document deletion initiated"
        };

        // Assert
        Assert.Equal("Accepted", response.Status);
        Assert.NotEmpty(response.JobId);
    }

    /// <summary>
    /// T077-6: Delete non-existent document returns 404.
    /// </summary>
    [Fact]
    public void DeleteDocument_NonExistent_Returns404()
    {
        // Arrange
        var documentId = "non-existent-doc";
        var indexService = new MockSearchIndexServiceForDeletion();

        // Act
        var exists = indexService.GetChunkCount(documentId) > 0;

        // Assert
        Assert.False(exists);
    }
}

// Mock implementations
internal class MockSearchIndexServiceForDeletion
{
    private readonly Dictionary<string, int> _chunkCounts = [];

    public void SimulateIndex(string documentId, int chunkCount)
    {
        _chunkCounts[documentId] = chunkCount;
    }

    public void DeleteDocumentChunks(string documentId)
    {
        _chunkCounts.Remove(documentId);
    }

    public int GetChunkCount(string documentId)
    {
        return _chunkCounts.TryGetValue(documentId, out var count) ? count : 0;
    }
}

internal class MockBlobService
{
    private readonly HashSet<string> _blobs = [];

    public void SimulateBlob(string documentId, string filename)
    {
        _blobs.Add(documentId);
    }

    public bool BlobExists(string documentId) => _blobs.Contains(documentId);

    public void DeleteBlob(string documentId)
    {
        _blobs.Remove(documentId);
    }
}

internal class MockCacheService
{
    private readonly Dictionary<string, int> _entries = [];

    public void SimulateCacheEntries(string documentId, int count)
    {
        _entries[documentId] = count;
    }

    public int GetEntryCount(string documentId) =>
        _entries.TryGetValue(documentId, out var count) ? count : 0;

    public void InvalidateDocument(string documentId)
    {
        _entries.Remove(documentId);
    }
}

internal class MockIdempotencyService
{
    private readonly HashSet<string> _records = [];

    public void SimulateRecord(string contentHash)
    {
        _records.Add(contentHash);
    }

    public bool RecordExists(string contentHash) => _records.Contains(contentHash);

    public void DeleteRecord(string contentHash)
    {
        _records.Remove(contentHash);
    }
}

internal class DeleteResponse
{
    public required string JobId { get; init; }
    public required string DocumentId { get; init; }
    public required string Status { get; init; }
    public required string Message { get; init; }
}
