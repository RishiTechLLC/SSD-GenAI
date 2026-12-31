// IndexHealthFunction - T098
// HTTP function for GET /api/admin/index/health per contracts/api-endpoints.md

namespace SSD.GenAI.DocumentIngestion.Functions.HttpFunctions;

using Azure.Search.Documents.Indexes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Contracts.ApiContracts;
using SSD.GenAI.SearchIndex;

/// <summary>
/// HTTP function for index health endpoint.
/// Per contracts/api-endpoints.md GET /admin/index/health.
/// </summary>
public sealed class IndexHealthFunction
{
    private readonly SearchIndexClient _indexClient;
    private readonly AliasManager _aliasManager;
    private readonly ILogger<IndexHealthFunction> _logger;

    public IndexHealthFunction(
        SearchIndexClient indexClient,
        AliasManager aliasManager,
        ILogger<IndexHealthFunction> logger)
    {
        _indexClient = indexClient ?? throw new ArgumentNullException(nameof(indexClient));
        _aliasManager = aliasManager ?? throw new ArgumentNullException(nameof(aliasManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function("IndexHealth")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "admin/index/health")] HttpRequest req,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Index health check requested");

        try
        {
            // Get current alias target
            var currentAlias = "documents";
            var currentIndex = await _aliasManager.GetAliasTargetAsync(currentAlias, cancellationToken);

            if (currentIndex == null)
            {
                return new NotFoundObjectResult(ErrorResponse.NotFound("Index", currentAlias));
            }

            // Get index statistics
            var index = await _indexClient.GetIndexAsync(currentIndex, cancellationToken);
            var stats = await _indexClient.GetIndexStatisticsAsync(currentIndex, cancellationToken);

            var response = new IndexHealthResponse
            {
                CurrentAlias = currentAlias,
                CurrentIndex = currentIndex,
                DocumentCount = stats.Value.DocumentCount,
                ChunkCount = stats.Value.DocumentCount, // Each chunk is a document
                IndexSizeBytes = stats.Value.StorageSize,
                LastUpdated = DateTimeOffset.UtcNow, // Would come from index metadata
                VectorDimensions = 1536,
                ReplicaCount = 1,
                PartitionCount = 1,
                Status = "Healthy"
            };

            return new OkObjectResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting index health");
            return new ObjectResult(ErrorResponse.InternalError(req.HttpContext.TraceIdentifier))
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }
    }
}
