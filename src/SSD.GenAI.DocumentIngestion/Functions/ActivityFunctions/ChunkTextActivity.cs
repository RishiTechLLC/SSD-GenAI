// ChunkTextActivity - T062
// Durable Functions activity for text chunking

namespace SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Activity function for chunking text.
/// Per research.md section 5: Recursive splitting.
/// </summary>
public sealed class ChunkTextActivity
{
    private readonly ITextChunker _chunker;
    private readonly ILogger<ChunkTextActivity> _logger;

    public ChunkTextActivity(ITextChunker chunker, ILogger<ChunkTextActivity> logger)
    {
        _chunker = chunker ?? throw new ArgumentNullException(nameof(chunker));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(ChunkTextActivity))]
    public Task<IReadOnlyList<TextChunk>> Run(
        [ActivityTrigger] ChunkTextInput input,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("ChunkText", input.DocumentId);

        _logger.LogInformation(
            "Starting text chunking for document {DocumentId}, text length: {Length}",
            input.DocumentId,
            input.Text.Length);

        var chunks = _chunker.ChunkText(
            input.Text,
            input.DocumentId,
            input.IndexVersion,
            input.ContentHash,
            input.AllowedRoles);

        _logger.LogInformation(
            "Chunking complete for document {DocumentId}, created {ChunkCount} chunks",
            input.DocumentId,
            chunks.Count);

        TelemetryConfiguration.RecordChunkCount(chunks.Count, input.DocumentId);

        return Task.FromResult(chunks);
    }
}

/// <summary>
/// Input for ChunkTextActivity.
/// </summary>
public sealed class ChunkTextInput
{
    public required string DocumentId { get; init; }
    public required string Text { get; init; }
    public required string IndexVersion { get; init; }
    public required string ContentHash { get; init; }
    public required string[] AllowedRoles { get; init; }
}
