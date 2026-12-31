// GenerateEmbeddingActivity - T063
// Durable Functions activity for embedding generation (fan-out target)

namespace SSD.GenAI.DocumentIngestion.Functions.ActivityFunctions;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Activity function for generating embeddings for a single chunk.
/// Per research.md section 2: Azure OpenAI text-embedding-3-small.
/// Used as fan-out target in Durable Functions orchestration.
/// </summary>
public sealed class GenerateEmbeddingActivity
{
    private readonly IEmbeddingService _embeddingService;
    private readonly ILogger<GenerateEmbeddingActivity> _logger;

    public GenerateEmbeddingActivity(IEmbeddingService embeddingService, ILogger<GenerateEmbeddingActivity> logger)
    {
        _embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(GenerateEmbeddingActivity))]
    public async Task<EmbeddedChunk> Run(
        [ActivityTrigger] TextChunk chunk,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("GenerateEmbedding", chunk.DocumentId);

        _logger.LogDebug(
            "Generating embedding for chunk {ChunkId}",
            chunk.ChunkId);

        var embeddedChunk = await _embeddingService.GenerateEmbeddingAsync(chunk, cancellationToken)
            .ConfigureAwait(false);

        _logger.LogDebug(
            "Embedding generated for chunk {ChunkId}, dimensions: {Dimensions}",
            chunk.ChunkId,
            embeddedChunk.Embedding.Length);

        return embeddedChunk;
    }
}

/// <summary>
/// Activity function for batch embedding generation.
/// Per research.md section 2: Batch size 16.
/// </summary>
public sealed class GenerateEmbeddingsBatchActivity
{
    private readonly IEmbeddingService _embeddingService;
    private readonly ILogger<GenerateEmbeddingsBatchActivity> _logger;

    public GenerateEmbeddingsBatchActivity(
        IEmbeddingService embeddingService,
        ILogger<GenerateEmbeddingsBatchActivity> logger)
    {
        _embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(GenerateEmbeddingsBatchActivity))]
    public async Task<IReadOnlyList<EmbeddedChunk>> Run(
        [ActivityTrigger] IReadOnlyList<TextChunk> chunks,
        CancellationToken cancellationToken)
    {
        if (chunks.Count == 0)
        {
            return [];
        }

        using var activity = TelemetryConfiguration.StartProcessingActivity(
            "GenerateEmbeddingsBatch",
            chunks[0].DocumentId);

        _logger.LogInformation(
            "Generating embeddings for batch of {ChunkCount} chunks for document {DocumentId}",
            chunks.Count,
            chunks[0].DocumentId);

        var embeddedChunks = await _embeddingService.GenerateEmbeddingsAsync(chunks, cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation(
            "Batch embedding complete for document {DocumentId}",
            chunks[0].DocumentId);

        return embeddedChunks;
    }
}
