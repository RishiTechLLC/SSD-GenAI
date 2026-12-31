// IPiiDetectionService - T047
// Interface for PII detection

namespace SSD.GenAI.DocumentIngestion.Services;

using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Service for detecting Personally Identifiable Information in text.
/// Per research.md section 4: Azure AI Content Safety PII detection.
/// </summary>
public interface IPiiDetectionService
{
    /// <summary>
    /// Detects PII entities in the provided text.
    /// </summary>
    /// <param name="text">Text to analyze.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Detection result with identified PII entities.</returns>
    Task<PiiDetectionResult> DetectPiiAsync(string text, CancellationToken cancellationToken);
}

/// <summary>
/// Service for redacting PII from text.
/// Per research.md section 4: Replace with category placeholders.
/// </summary>
public interface IPiiRedactionService
{
    /// <summary>
    /// Redacts detected PII entities from text.
    /// Replaces PII with category placeholders like [PERSON_NAME], [SSN], [EMAIL].
    /// </summary>
    /// <param name="detectionResult">PII detection result.</param>
    /// <returns>Text with PII replaced by placeholders.</returns>
    string RedactPii(PiiDetectionResult detectionResult);
}
