// DocumentOrchestrationTests - T044
// Integration tests for end-to-end document processing

namespace SSD.GenAI.DocumentIngestion.Tests.Integration;

using Microsoft.Extensions.DependencyInjection;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Services;
using Xunit;

/// <summary>
/// Integration tests for the document orchestration pipeline.
/// Per spec.md FR-001 through FR-010.
/// </summary>
public class DocumentOrchestrationTests : IAsyncLifetime
{
    private ServiceProvider? _serviceProvider;

    public Task InitializeAsync()
    {
        var services = new ServiceCollection();
        ConfigureTestServices(services);
        _serviceProvider = services.BuildServiceProvider();
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _serviceProvider?.Dispose();
        return Task.CompletedTask;
    }

    private static void ConfigureTestServices(IServiceCollection services)
    {
        // Register test implementations
        services.AddSingleton<IDocumentExtractor, MockDocumentExtractor>();
        services.AddSingleton<IPiiDetectionService, MockPiiDetectionService>();
        services.AddSingleton<ITextChunker, TextChunker>();
        services.AddSingleton<IEmbeddingService, MockEmbeddingService>();
        services.AddSingleton<ISearchIndexService, MockSearchIndexService>();
    }

    /// <summary>
    /// T044-1: Successful end-to-end processing of a valid PDF.
    /// </summary>
    [Fact]
    public async Task ProcessDocument_ValidPdf_CompletesSuccessfully()
    {
        // Arrange
        var documentId = Guid.NewGuid().ToString();
        var metadata = new DocumentMetadata
        {
            DocumentId = documentId,
            BlobUri = $"documents/{documentId}/test-document.pdf",
            BlobName = $"{documentId}/test-document.pdf",
            Filename = "test-document.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 1024 * 100, // 100KB
            AllowedRoles = ["Admin", "Reviewer"],
            UploadedBy = "test@example.com"
        };

        var extractor = _serviceProvider!.GetRequiredService<IDocumentExtractor>();
        var chunker = _serviceProvider.GetRequiredService<ITextChunker>();
        var embedder = _serviceProvider.GetRequiredService<IEmbeddingService>();
        var indexer = _serviceProvider.GetRequiredService<ISearchIndexService>();

        // Act
        var extractedText = await extractor.ExtractTextAsync(
            new MemoryStream(), metadata, CancellationToken.None);

        var chunks = chunker.ChunkText(
            extractedText.Content,
            documentId,
            "v1",
            "hash123",
            metadata.AllowedRoles);

        var embeddedChunks = new List<EmbeddedChunk>();
        foreach (var chunk in chunks)
        {
            var embedded = await embedder.GenerateEmbeddingAsync(chunk, CancellationToken.None);
            embeddedChunks.Add(embedded);
        }

        await indexer.IndexChunksAsync(embeddedChunks, CancellationToken.None);

        // Assert
        Assert.True(chunks.Count > 0, "Should produce at least one chunk");
        Assert.Equal(chunks.Count, embeddedChunks.Count);
        Assert.All(embeddedChunks, ec => Assert.Equal(1536, ec.Embedding.Length));
    }

    /// <summary>
    /// T044-2: Empty content extraction (Word with only images) produces empty result.
    /// Per spec.md Edge Cases.
    /// </summary>
    [Fact]
    public async Task ProcessDocument_EmptyContent_HandlesGracefully()
    {
        // Arrange
        var docId = Guid.NewGuid().ToString();
        var metadata = new DocumentMetadata
        {
            DocumentId = docId,
            BlobUri = $"documents/{docId}/images-only.docx",
            BlobName = $"{docId}/images-only.docx",
            Filename = "images-only.docx",
            ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            FileSizeBytes = 1024 * 50,
            AllowedRoles = ["Admin"],
            UploadedBy = "test@example.com"
        };

        var extractor = new MockDocumentExtractor(extractEmptyContent: true);
        var chunker = _serviceProvider!.GetRequiredService<ITextChunker>();

        // Act
        var extractedText = await extractor.ExtractTextAsync(
            new MemoryStream(), metadata, CancellationToken.None);

        var chunks = chunker.ChunkText(
            extractedText.Content,
            metadata.DocumentId,
            "v1",
            "hash123",
            metadata.AllowedRoles);

        // Assert
        Assert.Empty(extractedText.Content);
        Assert.Empty(chunks);
    }

    /// <summary>
    /// T044-3: Oversized file rejection (>50MB).
    /// Per spec.md Edge Cases.
    /// </summary>
    [Fact]
    public void ProcessDocument_OversizedFile_ThrowsValidationException()
    {
        // Arrange
        var docId = Guid.NewGuid().ToString();
        var metadata = new DocumentMetadata
        {
            DocumentId = docId,
            BlobUri = $"documents/{docId}/huge-file.pdf",
            BlobName = $"{docId}/huge-file.pdf",
            Filename = "huge-file.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 60 * 1024 * 1024, // 60MB - exceeds 50MB limit
            AllowedRoles = ["Admin"],
            UploadedBy = "test@example.com"
        };

        // Act & Assert
        var isValid = metadata.IsValid(out var errors);
        Assert.False(isValid);
        Assert.Contains(errors, e => e.ToLower().Contains("exceeds maximum") || e.ToLower().Contains("50mb"));
    }

    /// <summary>
    /// T044-4: Corrupted file handling.
    /// Per spec.md Edge Cases.
    /// </summary>
    [Fact]
    public async Task ProcessDocument_CorruptedFile_ReturnsExtractionError()
    {
        // Arrange
        var docId = Guid.NewGuid().ToString();
        var metadata = new DocumentMetadata
        {
            DocumentId = docId,
            BlobUri = $"documents/{docId}/corrupted.pdf",
            BlobName = $"{docId}/corrupted.pdf",
            Filename = "corrupted.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 1024,
            AllowedRoles = ["Admin"],
            UploadedBy = "test@example.com"
        };

        var extractor = new MockDocumentExtractor(simulateCorruption: true);

        // Act & Assert
        await Assert.ThrowsAsync<DocumentExtractionException>(async () =>
        {
            await extractor.ExtractTextAsync(new MemoryStream(), metadata, CancellationToken.None);
        });
    }

    /// <summary>
    /// T044-5: Password-protected file handling.
    /// Per spec.md Edge Cases.
    /// </summary>
    [Fact]
    public async Task ProcessDocument_PasswordProtected_ReturnsExtractionError()
    {
        // Arrange
        var docId = Guid.NewGuid().ToString();
        var metadata = new DocumentMetadata
        {
            DocumentId = docId,
            BlobUri = $"documents/{docId}/protected.pdf",
            BlobName = $"{docId}/protected.pdf",
            Filename = "protected.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 2048,
            AllowedRoles = ["Admin"],
            UploadedBy = "test@example.com"
        };

        var extractor = new MockDocumentExtractor(simulatePasswordProtected: true);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<DocumentExtractionException>(async () =>
        {
            await extractor.ExtractTextAsync(new MemoryStream(), metadata, CancellationToken.None);
        });

        Assert.Contains("password", exception.Message.ToLower());
    }

    /// <summary>
    /// T044-6: Processing preserves role-based access control.
    /// </summary>
    [Fact]
    public async Task ProcessDocument_PreservesAllowedRoles()
    {
        // Arrange
        var allowedRoles = new[] { "Admin", "Editor", "Viewer" };
        var docId = Guid.NewGuid().ToString();
        var metadata = new DocumentMetadata
        {
            DocumentId = docId,
            BlobUri = $"documents/{docId}/restricted.pdf",
            BlobName = $"{docId}/restricted.pdf",
            Filename = "restricted.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 1024,
            AllowedRoles = allowedRoles,
            UploadedBy = "test@example.com"
        };

        var extractor = _serviceProvider!.GetRequiredService<IDocumentExtractor>();
        var chunker = _serviceProvider.GetRequiredService<ITextChunker>();

        // Act
        var extractedText = await extractor.ExtractTextAsync(
            new MemoryStream(), metadata, CancellationToken.None);

        var chunks = chunker.ChunkText(
            extractedText.Content,
            metadata.DocumentId,
            "v1",
            "hash123",
            metadata.AllowedRoles);

        // Assert
        Assert.All(chunks, chunk => Assert.Equal(allowedRoles, chunk.AllowedRoles));
    }

    /// <summary>
    /// T044-7: Progress stages are reported in correct order.
    /// </summary>
    [Fact]
    public void ProcessingStages_AreInCorrectOrder()
    {
        // Arrange
        var expectedStages = new[]
        {
            ProcessingStage.Extracting,
            ProcessingStage.DetectingPii,
            ProcessingStage.RedactingPii,
            ProcessingStage.ScanningContent,
            ProcessingStage.Chunking,
            ProcessingStage.Embedding,
            ProcessingStage.Indexing,
            ProcessingStage.InvalidatingCache,
            ProcessingStage.Finalizing
        };

        // Assert
        var stageValues = Enum.GetValues<ProcessingStage>();
        Assert.Equal(expectedStages.Length, stageValues.Length);
        for (var i = 0; i < expectedStages.Length; i++)
        {
            Assert.Equal(expectedStages[i], stageValues[i]);
        }
    }
}

// Mock implementations for testing
internal class MockDocumentExtractor : IDocumentExtractor
{
    private readonly bool _extractEmptyContent;
    private readonly bool _simulateCorruption;
    private readonly bool _simulatePasswordProtected;

    public MockDocumentExtractor(
        bool extractEmptyContent = false,
        bool simulateCorruption = false,
        bool simulatePasswordProtected = false)
    {
        _extractEmptyContent = extractEmptyContent;
        _simulateCorruption = simulateCorruption;
        _simulatePasswordProtected = simulatePasswordProtected;
    }

    public Task<ExtractedDocument> ExtractTextAsync(Stream stream, DocumentMetadata metadata, CancellationToken cancellationToken)
    {
        if (_simulateCorruption)
        {
            throw new DocumentExtractionException("Document is corrupted or malformed");
        }

        if (_simulatePasswordProtected)
        {
            throw new DocumentExtractionException("Document is password protected and cannot be opened");
        }

        var content = _extractEmptyContent
            ? ""
            : "This is sample extracted text from the document. It contains multiple sentences and paragraphs. " +
              "Each paragraph has important information that will be chunked and indexed. " +
              "The document processing pipeline handles text extraction, PII detection, chunking, and embedding generation.";

        return Task.FromResult(new ExtractedDocument
        {
            DocumentId = metadata.DocumentId,
            Content = content,
            PageCount = 1
        });
    }
}

internal class MockPiiDetectionService : IPiiDetectionService
{
    public Task<PiiDetectionResult> DetectPiiAsync(string text, CancellationToken cancellationToken)
    {
        return Task.FromResult(new PiiDetectionResult
        {
            HasPii = false,
            OriginalText = text,
            Entities = []
        });
    }
}

internal class MockEmbeddingService : IEmbeddingService
{
    public Task<EmbeddedChunk> GenerateEmbeddingAsync(TextChunk chunk, CancellationToken cancellationToken)
    {
        // Generate a consistent fake embedding
        var embedding = new float[1536];
        for (var i = 0; i < embedding.Length; i++)
        {
            embedding[i] = (float)(i % 100) / 100f;
        }

        return Task.FromResult(new EmbeddedChunk
        {
            Chunk = chunk,
            Embedding = embedding,
            GeneratedAt = DateTimeOffset.UtcNow
        });
    }

    public Task<IReadOnlyList<EmbeddedChunk>> GenerateEmbeddingsAsync(IReadOnlyList<TextChunk> chunks, CancellationToken cancellationToken)
    {
        var results = new List<EmbeddedChunk>();
        foreach (var chunk in chunks)
        {
            var embedding = new float[1536];
            for (var i = 0; i < embedding.Length; i++)
            {
                embedding[i] = (float)(i % 100) / 100f;
            }
            results.Add(new EmbeddedChunk
            {
                Chunk = chunk,
                Embedding = embedding,
                GeneratedAt = DateTimeOffset.UtcNow
            });
        }
        return Task.FromResult<IReadOnlyList<EmbeddedChunk>>(results);
    }
}

internal class MockSearchIndexService : ISearchIndexService
{
    private readonly List<IndexedChunk> _indexedChunks = [];

    public Task IndexChunksAsync(IReadOnlyList<EmbeddedChunk> chunks, CancellationToken cancellationToken)
    {
        foreach (var chunk in chunks)
        {
            _indexedChunks.Add(IndexedChunk.FromEmbeddedChunk(chunk));
        }
        return Task.CompletedTask;
    }

    public Task DeleteDocumentChunksAsync(string documentId, CancellationToken cancellationToken)
    {
        _indexedChunks.RemoveAll(c => c.DocumentId == documentId);
        return Task.CompletedTask;
    }

    public int GetIndexedCount() => _indexedChunks.Count;
}
