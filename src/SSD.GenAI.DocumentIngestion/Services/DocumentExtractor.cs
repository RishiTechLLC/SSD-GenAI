// DocumentExtractor - T051
// Azure AI Document Intelligence text extraction per research.md section 1

namespace SSD.GenAI.DocumentIngestion.Services;

using System.Text;
using Azure;
using Azure.AI.DocumentIntelligence;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Extracts text from documents using Azure AI Document Intelligence.
/// Per research.md section 1: prebuilt-read model.
/// </summary>
public sealed class DocumentExtractor : IDocumentExtractor
{
    private readonly DocumentIntelligenceClient _client;
    private readonly ILogger<DocumentExtractor> _logger;

    public DocumentExtractor(DocumentIntelligenceClient client, ILogger<DocumentExtractor> logger)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ExtractedDocument> ExtractTextAsync(
        Stream stream,
        DocumentMetadata metadata,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("ExtractText", metadata.DocumentId);

        try
        {
            _logger.LogInformation(
                "Extracting text from document {DocumentId}, filename: {Filename}",
                metadata.DocumentId,
                metadata.Filename);

            // Use prebuilt-read model for text extraction
            var operation = await _client.AnalyzeDocumentAsync(
                WaitUntil.Completed,
                "prebuilt-read",
                BinaryData.FromStream(stream),
                cancellationToken: cancellationToken).ConfigureAwait(false);

            var result = operation.Value;

            // Build full content and page-level content
            var contentBuilder = new StringBuilder();
            var pages = new List<PageContent>();

            foreach (var page in result.Pages)
            {
                var pageBuilder = new StringBuilder();
                var startOffset = contentBuilder.Length;

                foreach (var line in page.Lines)
                {
                    pageBuilder.AppendLine(line.Content);
                }

                var pageContent = pageBuilder.ToString();
                contentBuilder.Append(pageContent);

                pages.Add(new PageContent
                {
                    PageNumber = page.PageNumber,
                    Content = pageContent,
                    StartOffset = startOffset,
                    EndOffset = contentBuilder.Length
                });
            }

            var content = contentBuilder.ToString();

            _logger.LogInformation(
                "Extracted {CharCount} characters from {PageCount} pages for document {DocumentId}",
                content.Length,
                pages.Count,
                metadata.DocumentId);

            return new ExtractedDocument
            {
                DocumentId = metadata.DocumentId,
                Content = content,
                PageCount = pages.Count,
                Pages = pages
            };
        }
        catch (RequestFailedException ex) when (ex.Status == 400)
        {
            _logger.LogWarning(
                ex,
                "Document extraction failed for {DocumentId}: Invalid document format",
                metadata.DocumentId);

            throw new DocumentExtractionException(
                $"Document is corrupted or in an unsupported format: {ex.Message}",
                ex);
        }
        catch (RequestFailedException ex) when (ex.Message.Contains("password", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                ex,
                "Document extraction failed for {DocumentId}: Password protected",
                metadata.DocumentId);

            throw new DocumentExtractionException(
                "Document is password protected and cannot be opened",
                ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error extracting text from document {DocumentId}",
                metadata.DocumentId);

            throw new DocumentExtractionException(
                $"Failed to extract text from document: {ex.Message}",
                ex);
        }
    }
}
