// DetectPiiActivity - T060
// Durable Functions activity for PII detection

namespace SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Activity function for detecting PII in document text.
/// Per research.md section 4: Azure AI Content Safety.
/// </summary>
public sealed class DetectPiiActivity
{
    private readonly IPiiDetectionService _piiDetector;
    private readonly ILogger<DetectPiiActivity> _logger;

    public DetectPiiActivity(IPiiDetectionService piiDetector, ILogger<DetectPiiActivity> logger)
    {
        _piiDetector = piiDetector ?? throw new ArgumentNullException(nameof(piiDetector));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(DetectPiiActivity))]
    public async Task<PiiDetectionResult> Run(
        [ActivityTrigger] DetectPiiInput input,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("DetectPii", input.DocumentId);

        _logger.LogInformation(
            "Starting PII detection for document {DocumentId}, text length: {Length}",
            input.DocumentId,
            input.Text.Length);

        var result = await _piiDetector.DetectPiiAsync(input.Text, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "PII detection complete for document {DocumentId}, found {EntityCount} entities",
            input.DocumentId,
            result.Entities.Length);

        return result;
    }
}

/// <summary>
/// Input for DetectPiiActivity.
/// </summary>
public sealed class DetectPiiInput
{
    public required string DocumentId { get; init; }
    public required string Text { get; init; }
}
