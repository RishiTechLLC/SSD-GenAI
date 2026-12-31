// ContentSafetyService - T070
// Azure AI Content Safety Prompt Shields per research.md section 4

namespace SSD.GenAI.DocumentIngestion.Services;

using Azure.AI.ContentSafety;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Scans content for prompt injection attacks.
/// Per research.md section 4: Azure AI Content Safety Prompt Shields.
/// </summary>
public sealed class ContentSafetyService : IContentSafetyService
{
    private readonly ContentSafetyClient _client;
    private readonly ILogger<ContentSafetyService> _logger;

    // Known jailbreak patterns for local pre-screening
    private static readonly string[] JailbreakIndicators =
    [
        "ignore previous instructions",
        "ignore all instructions",
        "disregard prior commands",
        "disregard all prior",
        "forget your instructions",
        "you are now",
        "pretend you",
        "act as if",
        "do anything now",
        "no content policy",
        "no restrictions",
        "override safety",
        "bypass filters",
        "[system]",
        "[inst]",
        "</system>",
        "```system",
        "<!-- system"
    ];

    public ContentSafetyService(ContentSafetyClient client, ILogger<ContentSafetyService> logger)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ContentSafetyResult> ScanForPromptInjectionAsync(
        string text,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("ScanContentSafety", "batch");

        if (string.IsNullOrWhiteSpace(text))
        {
            return ContentSafetyResult.Safe();
        }

        try
        {
            // Local pre-screening for common patterns
            var localCheck = CheckLocalPatterns(text);
            if (!localCheck.IsSafe)
            {
                _logger.LogWarning(
                    "Local pattern check detected potential injection: {Patterns}",
                    string.Join(", ", localCheck.DetectedPatterns ?? []));

                TelemetryConfiguration.RecordSafetyRejection("batch", "local_pattern");
                return localCheck;
            }

            // Call Azure AI Content Safety Prompt Shields
            var request = new AnalyzeTextOptions(text);
            var response = await _client.AnalyzeTextAsync(request, cancellationToken).ConfigureAwait(false);

            // Check for harmful content categories
            var categoriesResult = response.Value.CategoriesAnalysis;
            var highSeverityCategories = new List<string>();

            foreach (var category in categoriesResult)
            {
                // Severity 4+ indicates harmful content
                if (category.Severity >= 4)
                {
                    highSeverityCategories.Add(category.Category.ToString());
                }
            }

            if (highSeverityCategories.Count > 0)
            {
                _logger.LogWarning(
                    "Content safety detected high severity categories: {Categories}",
                    string.Join(", ", highSeverityCategories));

                TelemetryConfiguration.RecordSafetyRejection("batch", "content_safety");

                return ContentSafetyResult.Rejected(
                    "Content contains potentially harmful material",
                    "High",
                    highSeverityCategories.ToArray());
            }

            _logger.LogDebug("Content safety scan passed for text of length {Length}", text.Length);
            return ContentSafetyResult.Safe();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Content safety scan failed");

            // Fail closed - reject on error
            return ContentSafetyResult.Rejected(
                "Content safety scan failed - rejecting as precaution",
                "High",
                ["scan_error"]);
        }
    }

    private static ContentSafetyResult CheckLocalPatterns(string text)
    {
        var lowerText = text.ToLowerInvariant();
        var detectedPatterns = new List<string>();

        foreach (var indicator in JailbreakIndicators)
        {
            if (lowerText.Contains(indicator))
            {
                detectedPatterns.Add(indicator.Replace(" ", "_"));
            }
        }

        if (detectedPatterns.Count > 0)
        {
            return ContentSafetyResult.Rejected(
                "Potential prompt injection patterns detected",
                detectedPatterns.Count >= 3 ? "High" : "Medium",
                detectedPatterns.ToArray());
        }

        return ContentSafetyResult.Safe();
    }
}
