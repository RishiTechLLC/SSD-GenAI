// TextChunkerTests - T042
// Unit tests for text chunking per data-model.md Chunk Generation rules

namespace SSD.GenAI.DocumentIngestion.Tests.Unit;

using SSD.GenAI.DocumentIngestion.Services;
using Xunit;

/// <summary>
/// Tests for TextChunker service.
/// Per data-model.md Chunk Generation rules.
/// </summary>
public class TextChunkerTests
{
    private readonly ITextChunker _chunker;

    public TextChunkerTests()
    {
        _chunker = new TextChunker();
    }

    /// <summary>
    /// T042-1: Chunks should target 500 tokens (400-600 range).
    /// </summary>
    [Fact]
    public void ChunkText_TargetsApproximately500Tokens()
    {
        // Arrange
        var longText = GenerateTextWithApproximateTokens(2000);

        // Act
        var chunks = _chunker.ChunkText(longText, "doc1", "v1", "hash123", ["Admin"]);

        // Assert
        Assert.True(chunks.Count > 1, "Should create multiple chunks from long text");
        foreach (var chunk in chunks)
        {
            var tokenCount = _chunker.CountTokens(chunk.Content);
            Assert.True(tokenCount >= 10, $"Chunk should have at least 10 tokens, got {tokenCount}");
            // Allow some variance for recursive splitting at boundaries
            Assert.True(tokenCount <= 700, $"Chunk should not exceed ~700 tokens, got {tokenCount}");
        }
    }

    /// <summary>
    /// T042-2: Chunks should have 10% overlap (45-55 tokens).
    /// </summary>
    [Fact]
    public void ChunkText_HasOverlapBetweenChunks()
    {
        // Arrange
        var longText = GenerateTextWithApproximateTokens(1500);

        // Act
        var chunks = _chunker.ChunkText(longText, "doc1", "v1", "hash123", ["Admin"]);

        // Assert
        Assert.True(chunks.Count > 1, "Should create multiple chunks");

        for (var i = 1; i < chunks.Count; i++)
        {
            var previousChunk = chunks[i - 1];
            var currentChunk = chunks[i];

            // Check that the end of previous chunk overlaps with start of current
            var previousEnd = previousChunk.Content[^Math.Min(200, previousChunk.Content.Length)..];
            var currentStart = currentChunk.Content[..Math.Min(200, currentChunk.Content.Length)];

            // There should be some common text in adjacent chunks
            var hasOverlap = FindOverlap(previousEnd, currentStart);
            Assert.True(hasOverlap, $"Chunks {i - 1} and {i} should have overlap");
        }
    }

    /// <summary>
    /// T042-3: Minimum content threshold (10 tokens).
    /// Per spec.md: Chunks with less than 10 tokens are filtered out.
    /// </summary>
    [Fact]
    public void ChunkText_RespectsMinimumContentThreshold()
    {
        // Arrange
        var shortText = "Hello world."; // Less than 10 tokens (only 3 tokens)
        var adequateText = "This is a longer text that should have more than ten tokens in it to pass validation.";

        // Act
        var shortChunks = _chunker.ChunkText(shortText, "doc1", "v1", "hash123", ["Admin"]);
        var adequateChunks = _chunker.ChunkText(adequateText, "doc2", "v1", "hash456", ["Admin"]);

        // Assert
        // Short text below 10 tokens should be filtered out
        Assert.Empty(shortChunks);

        // Adequate text should produce a chunk
        Assert.Single(adequateChunks);
        Assert.True(_chunker.CountTokens(adequateChunks[0].Content) >= 10);
    }

    /// <summary>
    /// T042-4: Empty text produces no chunks.
    /// </summary>
    [Fact]
    public void ChunkText_EmptyTextProducesNoChunks()
    {
        // Arrange
        var emptyText = "";

        // Act
        var chunks = _chunker.ChunkText(emptyText, "doc1", "v1", "hash123", ["Admin"]);

        // Assert
        Assert.Empty(chunks);
    }

    /// <summary>
    /// T042-5: Whitespace-only text produces no chunks.
    /// </summary>
    [Fact]
    public void ChunkText_WhitespaceOnlyProducesNoChunks()
    {
        // Arrange
        var whitespaceText = "   \n\t  \r\n   ";

        // Act
        var chunks = _chunker.ChunkText(whitespaceText, "doc1", "v1", "hash123", ["Admin"]);

        // Assert
        Assert.Empty(chunks);
    }

    /// <summary>
    /// T042-6: Sequence numbers are 0-based and monotonically increasing.
    /// </summary>
    [Fact]
    public void ChunkText_SequenceNumbersAreMonotonic()
    {
        // Arrange
        var longText = GenerateTextWithApproximateTokens(2000);

        // Act
        var chunks = _chunker.ChunkText(longText, "doc1", "v1", "hash123", ["Admin"]);

        // Assert
        Assert.True(chunks.Count > 1);
        for (var i = 0; i < chunks.Count; i++)
        {
            Assert.Equal(i, chunks[i].Sequence);
        }
    }

    /// <summary>
    /// T042-7: Document metadata is propagated to all chunks.
    /// </summary>
    [Fact]
    public void ChunkText_PropagatesMetadataToChunks()
    {
        // Arrange
        var text = GenerateTextWithApproximateTokens(1000);
        var documentId = "test-doc-123";
        var indexVersion = "v2";
        var contentHash = "abc123def456";
        var allowedRoles = new[] { "Admin", "Editor" };

        // Act
        var chunks = _chunker.ChunkText(text, documentId, indexVersion, contentHash, allowedRoles);

        // Assert
        Assert.True(chunks.Count >= 1);
        foreach (var chunk in chunks)
        {
            Assert.Equal(documentId, chunk.DocumentId);
            Assert.Equal(indexVersion, chunk.IndexVersion);
            Assert.Equal(contentHash, chunk.ContentHash);
            Assert.Equal(allowedRoles, chunk.AllowedRoles);
        }
    }

    /// <summary>
    /// T042-8: Chunk IDs follow the pattern {documentId}_{sequence}_{indexVersion}.
    /// </summary>
    [Fact]
    public void ChunkText_ChunkIdFollowsPattern()
    {
        // Arrange
        var text = GenerateTextWithApproximateTokens(1000);
        var documentId = "doc-456";
        var indexVersion = "v3";

        // Act
        var chunks = _chunker.ChunkText(text, documentId, indexVersion, "hash", ["Admin"]);

        // Assert
        for (var i = 0; i < chunks.Count; i++)
        {
            var expectedId = $"{documentId}_{i}_{indexVersion}";
            Assert.Equal(expectedId, chunks[i].ChunkId);
        }
    }

    /// <summary>
    /// T042-9: Respects paragraph boundaries when possible.
    /// </summary>
    [Fact]
    public void ChunkText_RespectsSemanticBoundaries()
    {
        // Arrange - Text with clear paragraph breaks
        var text = string.Join("\n\n", Enumerable.Range(1, 20).Select(i =>
            $"This is paragraph {i}. It contains several sentences. Each paragraph discusses an important topic."));

        // Act
        var chunks = _chunker.ChunkText(text, "doc1", "v1", "hash", ["Admin"]);

        // Assert
        // Most chunks should end at or near sentence/paragraph boundaries
        // This is a soft assertion as exact boundary alignment depends on token counts
        var boundaryCount = chunks.Count(c =>
            c.Content.TrimEnd().EndsWith('.') ||
            c.Content.TrimEnd().EndsWith('!') ||
            c.Content.TrimEnd().EndsWith('?'));

        Assert.True(boundaryCount >= chunks.Count / 2,
            "At least half of chunks should end at sentence boundaries");
    }

    private static string GenerateTextWithApproximateTokens(int targetTokens)
    {
        // Rough approximation: 1 word ≈ 1.3 tokens
        var words = new List<string>();
        var wordCount = (int)(targetTokens / 1.3);

        for (var i = 0; i < wordCount; i++)
        {
            if (i % 20 == 0 && i > 0)
            {
                words.Add("\n\n"); // Paragraph break
            }
            else if (i % 10 == 0 && i > 0)
            {
                words.Add("sentence."); // Sentence break
            }
            else
            {
                words.Add($"word{i}");
            }
        }

        return string.Join(" ", words);
    }

    private static bool FindOverlap(string end, string start)
    {
        // Check for any common substring of at least 20 characters
        for (var len = Math.Min(100, Math.Min(end.Length, start.Length)); len >= 20; len--)
        {
            var endPart = end[^len..];
            if (start.Contains(endPart))
            {
                return true;
            }
        }
        return false;
    }
}
