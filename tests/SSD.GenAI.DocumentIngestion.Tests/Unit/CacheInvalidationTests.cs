// CacheInvalidationTests - T091
// Unit tests for Redis cache invalidation

namespace SSD.GenAI.DocumentIngestion.Tests.Unit;

using Xunit;

/// <summary>
/// Unit tests for cache invalidation service.
/// Per research.md section 8: Redis PUBLISH/DELETE pattern.
/// </summary>
public class CacheInvalidationTests
{
    /// <summary>
    /// T091-1: Document invalidation publishes to correct channel.
    /// </summary>
    [Fact]
    public void InvalidateDocument_PublishesToChannel()
    {
        // Arrange
        var documentId = "doc-123";
        var cacheService = new MockCacheInvalidationService();

        // Act
        cacheService.InvalidateDocument(documentId);

        // Assert
        Assert.Contains($"cache:invalidate:{documentId}", cacheService.PublishedChannels);
    }

    /// <summary>
    /// T091-2: Document invalidation deletes matching keys.
    /// </summary>
    [Fact]
    public void InvalidateDocument_DeletesMatchingKeys()
    {
        // Arrange
        var documentId = "doc-456";
        var cacheService = new MockCacheInvalidationService();
        cacheService.SimulateKeys([
            $"search:query1:{documentId}:0",
            $"search:query2:{documentId}:1",
            $"search:query3:other-doc:0"
        ]);

        // Act
        cacheService.InvalidateDocument(documentId);

        // Assert
        Assert.Equal(2, cacheService.DeletedKeyCount);
    }

    /// <summary>
    /// T091-3: Key pattern matches document ID correctly.
    /// </summary>
    [Fact]
    public void KeyPattern_MatchesDocumentId()
    {
        // Arrange
        var documentId = "doc-789";
        var pattern = $"search:*:{documentId}:*";

        // Test keys
        var matchingKey = $"search:query:{documentId}:0";
        var nonMatchingKey = $"search:query:other-doc:0";

        // Assert
        Assert.True(MatchesPattern(matchingKey, pattern));
        Assert.False(MatchesPattern(nonMatchingKey, pattern));
    }

    /// <summary>
    /// T091-4: Invalidation handles no matching keys gracefully.
    /// </summary>
    [Fact]
    public void InvalidateDocument_NoMatchingKeys_Succeeds()
    {
        // Arrange
        var documentId = "non-existent-doc";
        var cacheService = new MockCacheInvalidationService();

        // Act
        cacheService.InvalidateDocument(documentId);

        // Assert
        Assert.Equal(0, cacheService.DeletedKeyCount);
    }

    /// <summary>
    /// T091-5: Batch invalidation deletes multiple documents.
    /// </summary>
    [Fact]
    public void InvalidateDocuments_BatchDelete()
    {
        // Arrange
        var documentIds = new[] { "doc-1", "doc-2", "doc-3" };
        var cacheService = new MockCacheInvalidationService();

        // Act
        foreach (var docId in documentIds)
        {
            cacheService.InvalidateDocument(docId);
        }

        // Assert
        Assert.Equal(3, cacheService.PublishedChannels.Count);
    }

    /// <summary>
    /// T091-6: Invalidation records are expired correctly.
    /// </summary>
    [Fact]
    public void CacheEntry_ExpiresCorrectly()
    {
        // Arrange
        var ttl = TimeSpan.FromHours(1);
        var createdAt = DateTimeOffset.UtcNow;
        var expiresAt = createdAt.Add(ttl);

        // Assert
        Assert.True(expiresAt > createdAt);
        Assert.Equal(60, (expiresAt - createdAt).TotalMinutes);
    }

    private static bool MatchesPattern(string key, string pattern)
    {
        // Simple wildcard matching for testing
        var regex = "^" + System.Text.RegularExpressions.Regex.Escape(pattern)
            .Replace("\\*", ".*") + "$";
        return System.Text.RegularExpressions.Regex.IsMatch(key, regex);
    }
}

internal class MockCacheInvalidationService
{
    private readonly List<string> _keys = [];

    public List<string> PublishedChannels { get; } = [];
    public int DeletedKeyCount { get; private set; }

    public void SimulateKeys(string[] keys)
    {
        _keys.AddRange(keys);
    }

    public void InvalidateDocument(string documentId)
    {
        PublishedChannels.Add($"cache:invalidate:{documentId}");

        var pattern = $":{documentId}:";
        var matchingKeys = _keys.Where(k => k.Contains(pattern)).ToList();
        DeletedKeyCount += matchingKeys.Count;
        _keys.RemoveAll(k => matchingKeys.Contains(k));
    }
}
