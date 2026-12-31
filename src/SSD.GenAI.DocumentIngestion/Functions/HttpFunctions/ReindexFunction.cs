// ReindexFunction - T097
// HTTP function for POST /api/admin/reindex per contracts/api-endpoints.md

namespace SSD.GenAI.DocumentIngestion.Functions.HttpFunctions;

using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Contracts.ApiContracts;
using SSD.GenAI.DocumentIngestion.Orchestrations;

/// <summary>
/// HTTP function for admin reindex endpoint.
/// Per contracts/api-endpoints.md POST /admin/reindex.
/// </summary>
public sealed class ReindexFunction
{
    private readonly ILogger<ReindexFunction> _logger;

    public ReindexFunction(ILogger<ReindexFunction> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function("Reindex")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "admin/reindex")] HttpRequest req,
        [DurableClient] DurableTaskClient durableClient,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Reindex request received");

        try
        {
            // Parse request body
            var requestBody = await new StreamReader(req.Body).ReadToEndAsync(cancellationToken);
            var request = JsonSerializer.Deserialize<ReindexRequest>(requestBody);

            if (request == null || string.IsNullOrEmpty(request.TargetIndexVersion))
            {
                return new BadRequestObjectResult(
                    ErrorResponse.ValidationError("targetIndexVersion is required"));
            }

            // Start reindex orchestration
            var input = new ReindexInput
            {
                TargetIndexVersion = request.TargetIndexVersion,
                DeleteOldIndex = request.DeleteOldIndex,
                DocumentFilter = request.DocumentFilter
            };

            var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
                nameof(ReindexOrchestration),
                input);

            _logger.LogInformation(
                "Started reindex orchestration {InstanceId} for version {Version}",
                instanceId,
                request.TargetIndexVersion);

            var response = new ReindexResponse
            {
                JobId = instanceId,
                TargetIndex = $"documents-{request.TargetIndexVersion}",
                CurrentAlias = "documents",
                Status = "InProgress",
                EstimatedDocuments = 0, // Would be calculated
                Message = "Reindexing started"
            };

            return new AcceptedResult($"/api/jobs/{instanceId}", response);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Invalid JSON in reindex request");
            return new BadRequestObjectResult(
                ErrorResponse.ValidationError("Invalid request body"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting reindex");
            return new ObjectResult(ErrorResponse.InternalError(req.HttpContext.TraceIdentifier))
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }
    }
}
