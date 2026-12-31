// IDocumentExtractor - T046
// Interface for text extraction from documents

namespace SSD.GenAI.DocumentIngestion.Services;

using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Service for extracting text from PDF and Word documents.
/// Per research.md section 1: Azure AI Document Intelligence.
/// </summary>
public interface IDocumentExtractor
{
    /// <summary>
    /// Extracts text content from a document stream.
    /// </summary>
    /// <param name="stream">Document content stream.</param>
    /// <param name="metadata">Document metadata.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Extracted document content with page information.</returns>
    /// <exception cref="DocumentExtractionException">If extraction fails.</exception>
    Task<ExtractedDocument> ExtractTextAsync(
        Stream stream,
        DocumentMetadata metadata,
        CancellationToken cancellationToken);
}

/// <summary>
/// Result of document text extraction.
/// </summary>
public sealed class ExtractedDocument
{
    /// <summary>
    /// Document ID.
    /// </summary>
    public required string DocumentId { get; init; }

    /// <summary>
    /// Extracted text content.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Number of pages in the document.
    /// </summary>
    public int PageCount { get; init; }

    /// <summary>
    /// Page-level content with boundaries.
    /// </summary>
    public IReadOnlyList<PageContent>? Pages { get; init; }
}

/// <summary>
/// Content from a single page.
/// </summary>
public sealed class PageContent
{
    /// <summary>
    /// Page number (1-based).
    /// </summary>
    public int PageNumber { get; init; }

    /// <summary>
    /// Text content of the page.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Start offset in the full document content.
    /// </summary>
    public int StartOffset { get; init; }

    /// <summary>
    /// End offset in the full document content.
    /// </summary>
    public int EndOffset { get; init; }
}

/// <summary>
/// Exception thrown when document extraction fails.
/// </summary>
public class DocumentExtractionException : Exception
{
    public DocumentExtractionException(string message) : base(message) { }
    public DocumentExtractionException(string message, Exception inner) : base(message, inner) { }
}
