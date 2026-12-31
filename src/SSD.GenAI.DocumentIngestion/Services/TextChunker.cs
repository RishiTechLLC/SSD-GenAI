// TextChunker - T054
// Recursive text chunking per research.md section 5

namespace SSD.GenAI.DocumentIngestion.Services;

using Microsoft.ML.Tokenizers;
using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Recursive text chunker using semantic boundaries.
/// Per research.md section 5: 500 tokens, 10% overlap, Microsoft.ML.Tokenizers.
/// </summary>
public sealed class TextChunker : ITextChunker
{
    private const int TargetTokens = 500;
    private const int MinTokens = 10;
    private const int MaxTokens = 600;
    private const int OverlapTokens = 50; // 10% of 500

    private static readonly string[] Separators =
    [
        "\n\n",    // Paragraph break
        "\n",      // Line break
        ". ",      // Sentence end
        "! ",      // Exclamation
        "? ",      // Question
        "; ",      // Semicolon
        ": ",      // Colon
        ", ",      // Comma
        " ",       // Word boundary
        ""         // Character (last resort)
    ];

    private readonly Tokenizer _tokenizer;

    public TextChunker()
    {
        // Use cl100k_base tokenizer (GPT-4 / text-embedding-3)
        _tokenizer = TiktokenTokenizer.CreateForModel("gpt-4");
    }

    public IReadOnlyList<TextChunk> ChunkText(
        string text,
        string documentId,
        string indexVersion,
        string contentHash,
        string[] allowedRoles)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var chunks = new List<TextChunk>();
        var textSpans = SplitRecursively(text);

        for (var i = 0; i < textSpans.Count; i++)
        {
            var span = textSpans[i];
            if (string.IsNullOrWhiteSpace(span))
            {
                continue;
            }

            var tokenCount = CountTokens(span);
            if (tokenCount < MinTokens)
            {
                continue;
            }

            chunks.Add(new TextChunk
            {
                ChunkId = $"{documentId}_{chunks.Count}_{indexVersion}",
                DocumentId = documentId,
                Content = span,
                Sequence = chunks.Count,
                IndexVersion = indexVersion,
                ContentHash = contentHash,
                AllowedRoles = allowedRoles
            });
        }

        return chunks;
    }

    public int CountTokens(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        return _tokenizer.CountTokens(text);
    }

    private List<string> SplitRecursively(string text)
    {
        var result = new List<string>();
        SplitRecursivelyInternal(text, 0, result, null);
        return result;
    }

    private void SplitRecursivelyInternal(
        string text,
        int separatorIndex,
        List<string> result,
        string? previousOverlap)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var tokenCount = CountTokens(text);

        // If text fits in target size, add it (with overlap from previous)
        if (tokenCount <= MaxTokens)
        {
            var content = previousOverlap != null
                ? previousOverlap + text
                : text;

            if (CountTokens(content) >= MinTokens)
            {
                result.Add(content.Trim());
            }
            return;
        }

        // Find separator to use
        if (separatorIndex >= Separators.Length)
        {
            // Can't split further, add as-is
            result.Add(text.Trim());
            return;
        }

        var separator = Separators[separatorIndex];
        var parts = SplitBySeparator(text, separator);

        if (parts.Count <= 1)
        {
            // This separator didn't help, try next
            SplitRecursivelyInternal(text, separatorIndex + 1, result, previousOverlap);
            return;
        }

        // Process parts, maintaining overlap
        var currentChunk = previousOverlap ?? "";
        string? overlap = null;

        foreach (var part in parts)
        {
            var testChunk = currentChunk + part;
            var testTokens = CountTokens(testChunk);

            if (testTokens > MaxTokens && currentChunk.Length > 0)
            {
                // Current chunk is full, emit it
                if (CountTokens(currentChunk) >= MinTokens)
                {
                    result.Add(currentChunk.Trim());
                }

                // Calculate overlap for next chunk
                overlap = GetOverlapText(currentChunk);
                currentChunk = overlap + part;
            }
            else
            {
                currentChunk = testChunk;
            }
        }

        // Handle remaining content
        if (!string.IsNullOrWhiteSpace(currentChunk))
        {
            var remainingTokens = CountTokens(currentChunk);
            if (remainingTokens > MaxTokens)
            {
                // Need to split further
                SplitRecursivelyInternal(currentChunk, separatorIndex + 1, result, null);
            }
            else if (remainingTokens >= MinTokens)
            {
                result.Add(currentChunk.Trim());
            }
        }
    }

    private static List<string> SplitBySeparator(string text, string separator)
    {
        if (string.IsNullOrEmpty(separator))
        {
            // Character-level split
            return text.Select(c => c.ToString()).ToList();
        }

        var parts = new List<string>();
        var index = 0;

        while (index < text.Length)
        {
            var nextIndex = text.IndexOf(separator, index, StringComparison.Ordinal);
            if (nextIndex == -1)
            {
                parts.Add(text[index..]);
                break;
            }

            parts.Add(text[index..(nextIndex + separator.Length)]);
            index = nextIndex + separator.Length;
        }

        return parts;
    }

    private string GetOverlapText(string text)
    {
        // Get approximately OverlapTokens from end of text
        var tokens = _tokenizer.EncodeToTokens(text, out _);
        if (tokens.Count <= OverlapTokens)
        {
            return text;
        }

        var overlapTokens = tokens.TakeLast(OverlapTokens).ToList();
        var overlapText = string.Join("", overlapTokens.Select(t => t.Value));

        return overlapText;
    }
}
