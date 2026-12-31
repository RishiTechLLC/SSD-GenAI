// CacheInvalidationService - T093
// Redis cache invalidation per research.md section 8

namespace SSD.GenAI.DocumentIngestion.Services;

using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using StackExchange.Redis;

/// <summary>
/// Service for invalidating semantic cache entries in Redis.
/// Per research.md section 8: PUBLISH/DELETE pattern.
/// </summary>
public sealed class CacheInvalidationService : ICacheInvalidationService
{
    private const string InvalidationChannel = "cache:invalidate";
    private const string SearchKeyPattern = "search:*:{0}:*";

    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<CacheInvalidationService> _logger;

    public CacheInvalidationService(IConnectionMultiplexer redis, ILogger<CacheInvalidationService> logger)
    {
        _redis = redis ?? throw new ArgumentNullException(nameof(redis));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<int> InvalidateDocumentAsync(string documentId, CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("InvalidateCache", documentId);

        var db = _redis.GetDatabase();
        var subscriber = _redis.GetSubscriber();
        var server = _redis.GetServers().First();

        // Publish invalidation notification for subscribers
        await subscriber.PublishAsync(
            RedisChannel.Literal($"{InvalidationChannel}:{documentId}"),
            documentId).ConfigureAwait(false);

        // Find and delete matching keys
        var pattern = string.Format(SearchKeyPattern, documentId);
        var keysToDelete = new List<RedisKey>();

        await foreach (var key in server.KeysAsync(pattern: pattern))
        {
            keysToDelete.Add(key);
        }

        if (keysToDelete.Count > 0)
        {
            await db.KeyDeleteAsync(keysToDelete.ToArray()).ConfigureAwait(false);
        }

        _logger.LogInformation(
            "Invalidated {Count} cache entries for document {DocumentId}",
            keysToDelete.Count,
            documentId);

        return keysToDelete.Count;
    }

    public async Task<int> InvalidateDocumentsAsync(
        IEnumerable<string> documentIds,
        CancellationToken cancellationToken)
    {
        var totalInvalidated = 0;

        foreach (var documentId in documentIds)
        {
            totalInvalidated += await InvalidateDocumentAsync(documentId, cancellationToken)
                .ConfigureAwait(false);
        }

        return totalInvalidated;
    }
}
