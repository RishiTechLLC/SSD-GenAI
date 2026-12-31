// InvalidateCacheActivity - T094
// Durable Functions activity for cache invalidation

namespace SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Activity function for invalidating cache entries.
/// Per constitution IX: Cache invalidation on document changes.
/// </summary>
public sealed class InvalidateCacheActivity
{
    private readonly ICacheInvalidationService _cacheService;
    private readonly ILogger<InvalidateCacheActivity> _logger;

    public InvalidateCacheActivity(
        ICacheInvalidationService cacheService,
        ILogger<InvalidateCacheActivity> logger)
    {
        _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(InvalidateCacheActivity))]
    public async Task<int> Run(
        [ActivityTrigger] string documentId,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("InvalidateCache", documentId);

        _logger.LogInformation("Invalidating cache for document {DocumentId}", documentId);

        var invalidatedCount = await _cacheService.InvalidateDocumentAsync(documentId, cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation(
            "Invalidated {Count} cache entries for document {DocumentId}",
            invalidatedCount,
            documentId);

        return invalidatedCount;
    }
}
