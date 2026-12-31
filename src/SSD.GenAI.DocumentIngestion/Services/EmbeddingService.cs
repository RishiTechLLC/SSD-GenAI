// EmbeddingService - T055
// Azure OpenAI embedding generation per research.md section 2

namespace SSD.GenAI.DocumentIngestion.Services;

using Azure.AI.OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenAI.Embeddings;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Generates embeddings using Azure OpenAI text-embedding-3-small.
/// Per research.md section 2: 1536 dimensions, batch size 16.
/// </summary>
public sealed class EmbeddingService : IEmbeddingService
{
    private const int BatchSize = 16;
    private const int VectorDimensions = 1536;

    private readonly AzureOpenAIClient _client;
    private readonly string _deploymentName;
    private readonly ILogger<EmbeddingService> _logger;

    public EmbeddingService(
        AzureOpenAIClient client,
        IConfiguration configuration,
        ILogger<EmbeddingService> logger)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _deploymentName = configuration["OpenAI:EmbeddingDeployment"] ?? "text-embedding-3-small";
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<EmbeddedChunk> GenerateEmbeddingAsync(TextChunk chunk, CancellationToken cancellationToken)
    {
        using var activity = TelemetryConfiguration.StartProcessingActivity("GenerateEmbedding", chunk.DocumentId);

        var embeddingClient = _client.GetEmbeddingClient(_deploymentName);

        var response = await RetryPolicies.ExecuteWithRetryAsync(
            async () => await embeddingClient.GenerateEmbeddingAsync(
                chunk.Content,
                cancellationToken: cancellationToken).ConfigureAwait(false),
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var embedding = response.Value.ToFloats().ToArray();

        _logger.LogDebug(
            "Generated embedding for chunk {ChunkId}, dimensions: {Dimensions}",
            chunk.ChunkId,
            embedding.Length);

        return new EmbeddedChunk
        {
            Chunk = chunk,
            Embedding = embedding,
            GeneratedAt = DateTimeOffset.UtcNow
        };
    }

    public async Task<IReadOnlyList<EmbeddedChunk>> GenerateEmbeddingsAsync(
        IReadOnlyList<TextChunk> chunks,
        CancellationToken cancellationToken)
    {
        if (chunks.Count == 0)
        {
            return [];
        }

        using var activity = TelemetryConfiguration.StartProcessingActivity(
            "GenerateEmbeddingsBatch",
            chunks[0].DocumentId);

        var results = new List<EmbeddedChunk>();
        var embeddingClient = _client.GetEmbeddingClient(_deploymentName);

        // Process in batches of 16 per research.md
        for (var i = 0; i < chunks.Count; i += BatchSize)
        {
            var batch = chunks.Skip(i).Take(BatchSize).ToList();
            var texts = batch.Select(c => c.Content).ToList();

            TelemetryConfiguration.RecordEmbeddingBatchSize(batch.Count, chunks[0].DocumentId);

            var response = await RetryPolicies.ExecuteWithRetryAsync(
                async () => await embeddingClient.GenerateEmbeddingsAsync(
                    texts,
                    cancellationToken: cancellationToken).ConfigureAwait(false),
                cancellationToken: cancellationToken).ConfigureAwait(false);

            for (var j = 0; j < batch.Count; j++)
            {
                var embedding = response.Value[j].ToFloats().ToArray();
                results.Add(new EmbeddedChunk
                {
                    Chunk = batch[j],
                    Embedding = embedding,
                    GeneratedAt = DateTimeOffset.UtcNow
                });
            }

            _logger.LogInformation(
                "Generated embeddings for batch {BatchNumber}/{TotalBatches}, chunks: {ChunkCount}",
                (i / BatchSize) + 1,
                (chunks.Count + BatchSize - 1) / BatchSize,
                batch.Count);
        }

        TelemetryConfiguration.RecordChunkCount(results.Count, chunks[0].DocumentId);

        return results;
    }
}
