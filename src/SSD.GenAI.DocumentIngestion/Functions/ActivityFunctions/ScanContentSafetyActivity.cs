// ScanContentSafetyActivity - T071
// Durable Functions activity for content safety scanning

namespace SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Activity function for scanning content for prompt injection.
/// Per research.md section 4: Azure AI Content Safety Prompt Shields.
/// </summary>
public sealed class ScanContentSafetyActivity
{
    private readonly IContentSafetyService _contentSafetyService;
    private readonly ILogger<ScanContentSafetyActivity> _logger;

    public ScanContentSafetyActivity(
        IContentSafetyService contentSafetyService,
        ILogger<ScanContentSafetyActivity> logger)
    {
        _contentSafetyService = contentSafetyService ?? throw new ArgumentNullException(nameof(contentSafetyService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(ScanContentSafetyActivity))]
    public async Task<ContentSafetyResult> Run(
        [ActivityTrigger] ScanContentInput input,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("ScanContentSafety", input.DocumentId);

        _logger.LogInformation(
            "Starting content safety scan for document {DocumentId}, text length: {Length}",
            input.DocumentId,
            input.Text.Length);

        var result = await _contentSafetyService.ScanForPromptInjectionAsync(input.Text, cancellationToken)
            .ConfigureAwait(false);

        if (result.IsSafe)
        {
            _logger.LogInformation(
                "Content safety scan passed for document {DocumentId}",
                input.DocumentId);
        }
        else
        {
            _logger.LogWarning(
                "Content safety scan FAILED for document {DocumentId}: {Reason}",
                input.DocumentId,
                result.RejectionReason);

            TelemetryConfiguration.RecordSafetyRejection(input.DocumentId, result.RejectionReason ?? "unknown");
        }

        return result;
    }
}

/// <summary>
/// Input for ScanContentSafetyActivity.
/// </summary>
public sealed class ScanContentInput
{
    public required string DocumentId { get; init; }
    public required string Text { get; init; }
}
