// ITextChunker - T048
// Interface for recursive text chunking

namespace SSD.GenAI.DocumentIngestion.Services;

using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Service for splitting text into chunks for embedding.
/// Per research.md section 5: Recursive splitting with 500 tokens, 10% overlap.
/// </summary>
public interface ITextChunker
{
    /// <summary>
    /// Splits text into chunks suitable for embedding.
    /// </summary>
    /// <param name="text">Text to chunk.</param>
    /// <param name="documentId">Parent document ID.</param>
    /// <param name="indexVersion">Target index version.</param>
    /// <param name="contentHash">Document content hash.</param>
    /// <param name="allowedRoles">Roles permitted to access.</param>
    /// <returns>List of text chunks.</returns>
    IReadOnlyList<TextChunk> ChunkText(
        string text,
        string documentId,
        string indexVersion,
        string contentHash,
        string[] allowedRoles);

    /// <summary>
    /// Counts tokens in text using the cl100k_base tokenizer.
    /// Per research.md section 5: Microsoft.ML.Tokenizers.
    /// </summary>
    /// <param name="text">Text to count.</param>
    /// <returns>Token count.</returns>
    int CountTokens(string text);
}
