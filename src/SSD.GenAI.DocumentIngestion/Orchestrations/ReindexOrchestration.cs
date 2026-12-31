// ReindexOrchestration - T099
// Durable Functions orchestration for zero-downtime reindexing

namespace SSD.GenAI.DocumentIngestion.Orchestrations;

using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Contracts.ApiContracts;
using SSD.GenAI.DocumentIngestion.Infrastructure;

/// <summary>
/// Orchestrates zero-downtime reindexing via alias swap.
/// Per research.md section 10.
/// </summary>
public sealed class ReindexOrchestration
{
    private readonly ILogger<ReindexOrchestration> _logger;

    public ReindexOrchestration(ILogger<ReindexOrchestration> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(ReindexOrchestration))]
    public async Task<ReindexResult> Run(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<ReindexInput>()
            ?? throw new InvalidOperationException("Reindex input is required");

        var jobId = context.InstanceId;

        if (!context.IsReplaying)
        {
            _logger.LogInformation(
                "Starting reindex to version {Version}, job {JobId}",
                input.TargetIndexVersion,
                jobId);
        }

        try
        {
            // Step 1: Create new index with target version
            var newIndexName = await context.CallActivityAsync<string>(
                nameof(CreateIndexVersionActivity),
                input.TargetIndexVersion);

            // Step 2: Get list of documents to reindex
            var documentIds = await context.CallActivityAsync<string[]>(
                nameof(GetDocumentsToReindexActivity),
                input.DocumentFilter);

            // Step 3: Reindex each document to new index
            var reindexTasks = new List<Task>();
            foreach (var documentId in documentIds)
            {
                reindexTasks.Add(context.CallActivityAsync(
                    nameof(ReindexDocumentActivity),
                    new ReindexDocumentInput
                    {
                        DocumentId = documentId,
                        TargetIndex = newIndexName
                    }));
            }

            await Task.WhenAll(reindexTasks);

            // Step 4: Swap alias to new index
            await context.CallActivityAsync(
                nameof(SwapIndexAliasActivity),
                new SwapAliasInput
                {
                    AliasName = "documents",
                    NewTargetIndex = newIndexName
                });

            // Step 5: Delete old index if requested
            if (input.DeleteOldIndex)
            {
                // Note: In production, add a grace period before deletion
                // await context.CallActivityAsync(nameof(DeleteOldIndexActivity), oldIndexName);
            }

            if (!context.IsReplaying)
            {
                _logger.LogInformation(
                    "Reindex completed: {DocumentCount} documents reindexed to {Index}",
                    documentIds.Length,
                    newIndexName);
            }

            return new ReindexResult
            {
                Success = true,
                DocumentsReindexed = documentIds.Length,
                NewIndexName = newIndexName
            };
        }
        catch (Exception ex)
        {
            if (!context.IsReplaying)
            {
                _logger.LogError(ex, "Reindex failed for version {Version}", input.TargetIndexVersion);
            }

            return new ReindexResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }
}

/// <summary>
/// Input for ReindexOrchestration.
/// </summary>
public sealed class ReindexInput
{
    public required string TargetIndexVersion { get; init; }
    public bool DeleteOldIndex { get; init; }
    public DocumentFilter? DocumentFilter { get; init; }
}

/// <summary>
/// Result of reindex operation.
/// </summary>
public sealed class ReindexResult
{
    public bool Success { get; init; }
    public int DocumentsReindexed { get; init; }
    public string? NewIndexName { get; init; }
    public string? ErrorMessage { get; init; }
}

/// <summary>
/// Input for reindex document activity.
/// </summary>
public sealed class ReindexDocumentInput
{
    public required string DocumentId { get; init; }
    public required string TargetIndex { get; init; }
}

/// <summary>
/// Input for swap alias activity.
/// </summary>
public sealed class SwapAliasInput
{
    public required string AliasName { get; init; }
    public required string NewTargetIndex { get; init; }
}

// Activity stubs - would be implemented with actual logic
public sealed class CreateIndexVersionActivity
{
    [Function(nameof(CreateIndexVersionActivity))]
    public Task<string> Run([ActivityTrigger] string version)
    {
        return Task.FromResult($"documents-{version}");
    }
}

public sealed class GetDocumentsToReindexActivity
{
    [Function(nameof(GetDocumentsToReindexActivity))]
    public Task<string[]> Run([ActivityTrigger] DocumentFilter? filter)
    {
        // Would query storage for document IDs matching filter
        return Task.FromResult(Array.Empty<string>());
    }
}

public sealed class ReindexDocumentActivity
{
    [Function(nameof(ReindexDocumentActivity))]
    public Task Run([ActivityTrigger] ReindexDocumentInput input)
    {
        // Would re-process and index document to new index
        return Task.CompletedTask;
    }
}

public sealed class SwapIndexAliasActivity
{
    [Function(nameof(SwapIndexAliasActivity))]
    public Task Run([ActivityTrigger] SwapAliasInput input)
    {
        // Would call AliasManager.SwapAliasAsync
        return Task.CompletedTask;
    }
}
