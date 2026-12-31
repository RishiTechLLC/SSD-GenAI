// RedactPiiActivity - T061
// Durable Functions activity for PII redaction

namespace SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Activity function for redacting PII from document text.
/// Per research.md section 4: Replace with category placeholders.
/// </summary>
public sealed class RedactPiiActivity
{
    private readonly IPiiRedactionService _redactor;
    private readonly ILogger<RedactPiiActivity> _logger;

    public RedactPiiActivity(IPiiRedactionService redactor, ILogger<RedactPiiActivity> logger)
    {
        _redactor = redactor ?? throw new ArgumentNullException(nameof(redactor));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(RedactPiiActivity))]
    public Task<string> Run(
        [ActivityTrigger] RedactPiiInput input,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("RedactPii", input.DocumentId);

        _logger.LogInformation(
            "Starting PII redaction for document {DocumentId}, {EntityCount} entities to redact",
            input.DocumentId,
            input.DetectionResult.Entities.Length);

        var redactedText = _redactor.RedactPii(input.DetectionResult);

        _logger.LogInformation(
            "PII redaction complete for document {DocumentId}",
            input.DocumentId);

        return Task.FromResult(redactedText);
    }
}

/// <summary>
/// Input for RedactPiiActivity.
/// </summary>
public sealed class RedactPiiInput
{
    public required string DocumentId { get; init; }
    public required PiiDetectionResult DetectionResult { get; init; }
}
