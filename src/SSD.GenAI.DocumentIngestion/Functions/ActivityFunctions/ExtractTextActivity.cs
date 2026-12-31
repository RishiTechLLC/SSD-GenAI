// ExtractTextActivity - T059
// Durable Functions activity for text extraction

namespace SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;

using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Activity function for extracting text from documents.
/// Per research.md section 1: Azure AI Document Intelligence.
/// </summary>
public sealed class ExtractTextActivity
{
    private readonly IDocumentExtractor _extractor;
    private readonly BlobServiceClient _blobClient;
    private readonly ILogger<ExtractTextActivity> _logger;

    public ExtractTextActivity(
        IDocumentExtractor extractor,
        BlobServiceClient blobClient,
        ILogger<ExtractTextActivity> logger)
    {
        _extractor = extractor ?? throw new ArgumentNullException(nameof(extractor));
        _blobClient = blobClient ?? throw new ArgumentNullException(nameof(blobClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(ExtractTextActivity))]
    public async Task<ExtractTextResult> Run(
        [ActivityTrigger] ExtractTextInput input,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("ExtractText", input.DocumentId);

        _logger.LogInformation(
            "Starting text extraction for document {DocumentId}",
            input.DocumentId);

        // Download blob content
        var containerClient = _blobClient.GetBlobContainerClient(input.ContainerName);
        var blobClient = containerClient.GetBlobClient(input.BlobName);

        using var stream = new MemoryStream();
        await blobClient.DownloadToAsync(stream, cancellationToken).ConfigureAwait(false);
        stream.Position = 0;

        // Extract text
        var extractedDoc = await _extractor.ExtractTextAsync(
            stream,
            input.Metadata,
            cancellationToken).ConfigureAwait(false);

        // Compute content hash for idempotency
        stream.Position = 0;
        var contentHash = await ContentHasher.ComputeHashAsync(stream).ConfigureAwait(false);

        _logger.LogInformation(
            "Extracted {CharCount} characters, {PageCount} pages for document {DocumentId}",
            extractedDoc.Content.Length,
            extractedDoc.PageCount,
            input.DocumentId);

        return new ExtractTextResult
        {
            DocumentId = input.DocumentId,
            Content = extractedDoc.Content,
            PageCount = extractedDoc.PageCount,
            ContentHash = contentHash
        };
    }
}

/// <summary>
/// Input for ExtractTextActivity.
/// </summary>
public sealed class ExtractTextInput
{
    public required string DocumentId { get; init; }
    public required string ContainerName { get; init; }
    public required string BlobName { get; init; }
    public required DocumentMetadata Metadata { get; init; }
}

/// <summary>
/// Output from ExtractTextActivity.
/// </summary>
public sealed class ExtractTextResult
{
    public required string DocumentId { get; init; }
    public required string Content { get; init; }
    public int PageCount { get; init; }
    public required string ContentHash { get; init; }
}
