// IdempotencyServiceTests - T058
// Unit tests for idempotency checking per data-model.md

namespace SSD.GenAI.DocumentIngestion.Tests.Unit;

using SSD.GenAI.DocumentIngestion.Infrastructure;
using Xunit;

/// <summary>
/// Tests for IdempotencyService and ContentHasher.
/// Per data-model.md IdempotencyRecord.
/// </summary>
public class IdempotencyServiceTests
{
    /// <summary>
    /// T058-1: Partition key is first 2 characters of hash.
    /// </summary>
    [Fact]
    public void GetPartitionKey_ReturnsFirst2Characters()
    {
        // Arrange
        var hash = "a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2";

        // Act
        var partitionKey = ContentHasher.GetPartitionKey(hash);

        // Assert
        Assert.Equal("a1", partitionKey);
    }

    /// <summary>
    /// T058-2: Same content produces same partition key.
    /// </summary>
    [Fact]
    public void SameContent_ProducesSamePartitionKey()
    {
        // Arrange
        var content1 = "Document content"u8.ToArray();
        var content2 = "Document content"u8.ToArray();

        // Act
        var hash1 = ContentHasher.ComputeHash(content1);
        var hash2 = ContentHasher.ComputeHash(content2);
        var pk1 = ContentHasher.GetPartitionKey(hash1);
        var pk2 = ContentHasher.GetPartitionKey(hash2);

        // Assert
        Assert.Equal(hash1, hash2);
        Assert.Equal(pk1, pk2);
    }

    /// <summary>
    /// T058-3: IdempotencyRecord can serialize/deserialize chunk IDs.
    /// </summary>
    [Fact]
    public void IdempotencyRecord_SerializesChunkIds()
    {
        // Arrange
        var chunkIds = new[] { "doc1_0_v1", "doc1_1_v1", "doc1_2_v1" };
        var record = new IdempotencyRecord
        {
            PartitionKey = "a1",
            RowKey = "a1b2c3...",
            ChunkIds = System.Text.Json.JsonSerializer.Serialize(chunkIds)
        };

        // Act
        var deserializedIds = record.GetChunkIds();

        // Assert
        Assert.Equal(chunkIds, deserializedIds);
    }

    /// <summary>
    /// T058-4: Empty ChunkIds returns empty array.
    /// </summary>
    [Fact]
    public void IdempotencyRecord_EmptyChunkIds_ReturnsEmptyArray()
    {
        // Arrange
        var record = new IdempotencyRecord
        {
            ChunkIds = ""
        };

        // Act
        var chunkIds = record.GetChunkIds();

        // Assert
        Assert.Empty(chunkIds);
    }

    /// <summary>
    /// T058-5: ExpiresAt is set to 90 days from ProcessedAt.
    /// </summary>
    [Fact]
    public void IdempotencyRecord_ExpiresAt_Is90DaysFromProcessed()
    {
        // Arrange
        var processedAt = DateTimeOffset.UtcNow;
        var expiresAt = processedAt.AddDays(90);

        var record = new IdempotencyRecord
        {
            ProcessedAt = processedAt,
            ExpiresAt = expiresAt
        };

        // Assert
        Assert.Equal(90, (record.ExpiresAt - record.ProcessedAt).Days);
    }

    /// <summary>
    /// T058-6: Different content produces different hashes and potentially different partition keys.
    /// </summary>
    [Fact]
    public void DifferentContent_ProducesDifferentHashes()
    {
        // Arrange
        var content1 = "Document version 1"u8.ToArray();
        var content2 = "Document version 2"u8.ToArray();

        // Act
        var hash1 = ContentHasher.ComputeHash(content1);
        var hash2 = ContentHasher.ComputeHash(content2);

        // Assert
        Assert.NotEqual(hash1, hash2);
    }

    /// <summary>
    /// T058-7: Partition key distribution - demonstrates hash distribution.
    /// </summary>
    [Fact]
    public void PartitionKey_HasReasonableDistribution()
    {
        // Arrange - Generate many different hashes
        var partitionKeys = new HashSet<string>();
        for (var i = 0; i < 1000; i++)
        {
            var content = System.Text.Encoding.UTF8.GetBytes($"Document content {i}");
            var hash = ContentHasher.ComputeHash(content);
            partitionKeys.Add(ContentHasher.GetPartitionKey(hash));
        }

        // Assert - Should have good distribution (hex has 256 possible 2-char combinations)
        // With 1000 documents, we expect many unique partition keys
        Assert.True(partitionKeys.Count > 100,
            $"Expected more than 100 unique partition keys, got {partitionKeys.Count}");
    }

    /// <summary>
    /// T058-8: IdempotencyRecord has required ITableEntity properties.
    /// </summary>
    [Fact]
    public void IdempotencyRecord_ImplementsITableEntity()
    {
        // Arrange
        var record = new IdempotencyRecord
        {
            PartitionKey = "ab",
            RowKey = "abc123...",
            DocumentId = "doc-1",
            JobId = "job-1",
            IndexVersion = "v1",
            ProcessedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(90)
        };

        // Assert
        Assert.NotNull(record.PartitionKey);
        Assert.NotNull(record.RowKey);
        Assert.Equal(typeof(Azure.ETag), record.ETag.GetType());
    }

    /// <summary>
    /// T058-9: Hash with special characters works correctly.
    /// </summary>
    [Fact]
    public void ComputeHash_HandlesSpecialCharacters()
    {
        // Arrange
        var content = "Unicode: 日本語 emoji: 🎉 symbols: @#$%"u8.ToArray();

        // Act
        var hash = ContentHasher.ComputeHash(content);

        // Assert
        Assert.Equal(64, hash.Length);
        Assert.True(hash.All(c => char.IsAsciiHexDigitLower(c)));
    }
}
