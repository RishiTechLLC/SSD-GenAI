// JobStatusFunction - T067
// HTTP function for GET /api/jobs/{id} per contracts/api-endpoints.md

namespace SSD.GenAI.DocumentIngestion.Functions.HttpFunctions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Contracts.ApiContracts;

/// <summary>
/// HTTP function for job status endpoint.
/// Per contracts/api-endpoints.md GET /jobs/{jobId}.
/// </summary>
public sealed class JobStatusFunction
{
    private readonly ILogger<JobStatusFunction> _logger;

    public JobStatusFunction(ILogger<JobStatusFunction> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function("GetJobStatus")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "jobs/{jobId}")] HttpRequest req,
        [DurableClient] DurableTaskClient durableClient,
        string jobId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Getting status for job {JobId}", jobId);

        if (string.IsNullOrEmpty(jobId))
        {
            return new BadRequestObjectResult(ErrorResponse.ValidationError("Job ID is required"));
        }

        try
        {
            var metadata = await durableClient.GetInstanceAsync(jobId);

            if (metadata == null)
            {
                return new NotFoundObjectResult(ErrorResponse.NotFound("Job", jobId));
            }

            var response = MapToResponse(metadata, jobId);
            return new OkObjectResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting status for job {JobId}", jobId);
            return new ObjectResult(ErrorResponse.InternalError(req.HttpContext.TraceIdentifier))
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }
    }

    private static JobStatusResponse MapToResponse(OrchestrationMetadata metadata, string jobId)
    {
        // Map orchestration status to job status
        var status = metadata.RuntimeStatus switch
        {
            OrchestrationRuntimeStatus.Pending => "Queued",
            OrchestrationRuntimeStatus.Running => "Processing",
            OrchestrationRuntimeStatus.Completed => "Completed",
            OrchestrationRuntimeStatus.Failed => "Failed",
            OrchestrationRuntimeStatus.Terminated => "Failed",
            OrchestrationRuntimeStatus.Suspended => "Processing",
            _ => "Unknown"
        };

        // Try to extract document info from input
        var documentId = "";
        var filename = "";

        if (metadata.SerializedInput != null)
        {
            try
            {
                var input = System.Text.Json.JsonSerializer.Deserialize<OrchestrationInputSummary>(metadata.SerializedInput);
                documentId = input?.DocumentId ?? "";
                filename = input?.Filename ?? "";
            }
            catch
            {
                // Ignore deserialization errors
            }
        }

        // Try to extract result info
        var chunkCount = 0;
        string? errorMessage = null;

        if (metadata.SerializedOutput != null && status == "Completed")
        {
            try
            {
                var output = System.Text.Json.JsonSerializer.Deserialize<ProcessingResultSummary>(metadata.SerializedOutput);
                chunkCount = output?.ChunkCount ?? 0;
                errorMessage = output?.ErrorMessage;
            }
            catch
            {
                // Ignore deserialization errors
            }
        }

        return new JobStatusResponse
        {
            JobId = jobId,
            DocumentId = documentId,
            Filename = filename,
            Status = status,
            Stage = status == "Processing" ? "Processing" : null,
            Progress = status == "Completed" ? 100 : (status == "Processing" ? 50 : 0),
            ChunkCount = chunkCount,
            TotalChunks = chunkCount,
            CreatedAt = metadata.CreatedAt,
            StartedAt = metadata.CreatedAt, // Durable Functions starts immediately
            CompletedAt = status == "Completed" || status == "Failed" ? metadata.LastUpdatedAt : null,
            ErrorMessage = errorMessage
        };
    }

    // Helper classes for deserialization
    private sealed class OrchestrationInputSummary
    {
        public string? DocumentId { get; set; }
        public string? Filename { get; set; }
    }

    private sealed class ProcessingResultSummary
    {
        public bool IsSuccess { get; set; }
        public int ChunkCount { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
