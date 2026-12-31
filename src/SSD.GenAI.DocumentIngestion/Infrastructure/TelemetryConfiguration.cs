// TelemetryConfiguration - T036, T100 (correlation IDs), T106 (custom spans), T107 (custom metrics)
// OpenTelemetry setup per research.md section 11

namespace SSD.GenAI.DocumentIngestion.Infrastructure;

using System.Diagnostics;
using System.Diagnostics.Metrics;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

/// <summary>
/// OpenTelemetry configuration for distributed tracing and metrics.
/// Per research.md section 11.
/// </summary>
public static class TelemetryConfiguration
{
    /// <summary>
    /// Activity source for document ingestion tracing.
    /// </summary>
    public static readonly ActivitySource ActivitySource = new("DocumentIngestion", "1.0.0");

    /// <summary>
    /// Meter for document ingestion metrics.
    /// </summary>
    public static readonly Meter Meter = new("DocumentIngestion", "1.0.0");

    // Additional custom metrics per research.md section 11
    private static readonly Counter<long> DocumentsProcessed = Meter.CreateCounter<long>(
        "document.processed.total",
        unit: "documents",
        description: "Total number of documents processed");

    private static readonly Counter<long> PiiDetections = Meter.CreateCounter<long>(
        "document.pii.detected",
        unit: "detections",
        description: "Number of PII entities detected");

    private static readonly Histogram<double> ExtractionDuration = Meter.CreateHistogram<double>(
        "document.extraction.duration",
        unit: "ms",
        description: "Duration of text extraction in milliseconds");

    private static readonly Histogram<double> ChunkingDuration = Meter.CreateHistogram<double>(
        "document.chunking.duration",
        unit: "ms",
        description: "Duration of text chunking in milliseconds");

    private static readonly Histogram<double> IndexingDuration = Meter.CreateHistogram<double>(
        "document.indexing.duration",
        unit: "ms",
        description: "Duration of chunk indexing in milliseconds");

    // Custom metrics per research.md
    private static readonly Histogram<double> ProcessingDuration = Meter.CreateHistogram<double>(
        "document.processing.duration",
        unit: "ms",
        description: "Duration of document processing in milliseconds");

    private static readonly Counter<long> ChunkCount = Meter.CreateCounter<long>(
        "document.chunk.count",
        unit: "chunks",
        description: "Number of chunks created from documents");

    private static readonly Counter<long> SafetyRejected = Meter.CreateCounter<long>(
        "document.safety.rejected",
        unit: "documents",
        description: "Number of documents rejected by content safety");

    private static readonly Histogram<int> EmbeddingBatchSize = Meter.CreateHistogram<int>(
        "embedding.batch.size",
        unit: "chunks",
        description: "Size of embedding generation batches");

    /// <summary>
    /// Configures OpenTelemetry services.
    /// </summary>
    public static IServiceCollection AddDocumentIngestionTelemetry(
        this IServiceCollection services,
        string? connectionString)
    {
        services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource("DocumentIngestion")
                    .AddHttpClientInstrumentation();

                if (!string.IsNullOrEmpty(connectionString))
                {
                    tracing.AddAzureMonitorTraceExporter(options =>
                        options.ConnectionString = connectionString);
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter("DocumentIngestion")
                    .AddHttpClientInstrumentation();

                if (!string.IsNullOrEmpty(connectionString))
                {
                    metrics.AddAzureMonitorMetricExporter(options =>
                        options.ConnectionString = connectionString);
                }
            });

        return services;
    }

    /// <summary>
    /// Records document processing duration.
    /// </summary>
    public static void RecordProcessingDuration(double durationMs, string documentId, string status)
    {
        ProcessingDuration.Record(durationMs, new KeyValuePair<string, object?>("documentId", documentId),
            new KeyValuePair<string, object?>("status", status));
    }

    /// <summary>
    /// Records chunk count for a document.
    /// </summary>
    public static void RecordChunkCount(int count, string documentId)
    {
        ChunkCount.Add(count, new KeyValuePair<string, object?>("documentId", documentId));
    }

    /// <summary>
    /// Records content safety rejection.
    /// </summary>
    public static void RecordSafetyRejection(string documentId, string reason)
    {
        SafetyRejected.Add(1, new KeyValuePair<string, object?>("documentId", documentId),
            new KeyValuePair<string, object?>("reason", reason));
    }

    /// <summary>
    /// Records embedding batch size.
    /// </summary>
    public static void RecordEmbeddingBatchSize(int batchSize, string documentId)
    {
        EmbeddingBatchSize.Record(batchSize, new KeyValuePair<string, object?>("documentId", documentId));
    }

    /// <summary>
    /// Starts an activity for document processing.
    /// </summary>
    public static Activity? StartProcessingActivity(string operationName, string documentId)
    {
        var activity = ActivitySource.StartActivity(operationName, ActivityKind.Internal);
        activity?.SetTag("documentId", documentId);
        return activity;
    }

    /// <summary>
    /// Starts a named activity span for specific pipeline stages per T106.
    /// </summary>
    public static Activity? StartPipelineStageActivity(string stageName, string documentId, string? correlationId = null)
    {
        var activity = ActivitySource.StartActivity(stageName, ActivityKind.Internal);
        activity?.SetTag("documentId", documentId);
        activity?.SetTag("stage", stageName);

        if (!string.IsNullOrEmpty(correlationId))
        {
            activity?.SetTag("correlationId", correlationId);
        }
        else if (Activity.Current?.Id != null)
        {
            activity?.SetTag("correlationId", Activity.Current.Id);
        }

        return activity;
    }

    /// <summary>
    /// Gets the current correlation ID from the activity context.
    /// Per spec.md FR-018: Structured logging with correlation IDs.
    /// </summary>
    public static string GetCorrelationId()
    {
        return Activity.Current?.Id ?? Activity.Current?.RootId ?? Guid.NewGuid().ToString();
    }

    /// <summary>
    /// Creates a logging scope with correlation ID and document context.
    /// Per T100: Structured logging with correlation IDs.
    /// </summary>
    public static IDisposable? CreateLoggingScope(ILogger logger, string documentId, string? jobId = null)
    {
        var correlationId = GetCorrelationId();
        return logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["DocumentId"] = documentId,
            ["JobId"] = jobId ?? "unknown"
        });
    }

    /// <summary>
    /// Records documents processed metric.
    /// </summary>
    public static void RecordDocumentProcessed(string documentId, string status)
    {
        DocumentsProcessed.Add(1,
            new KeyValuePair<string, object?>("documentId", documentId),
            new KeyValuePair<string, object?>("status", status));
    }

    /// <summary>
    /// Records PII detection count.
    /// </summary>
    public static void RecordPiiDetection(string documentId, int count, string category)
    {
        PiiDetections.Add(count,
            new KeyValuePair<string, object?>("documentId", documentId),
            new KeyValuePair<string, object?>("category", category));
    }

    /// <summary>
    /// Records extraction duration metric per T106.
    /// </summary>
    public static void RecordExtractionDuration(double durationMs, string documentId)
    {
        ExtractionDuration.Record(durationMs,
            new KeyValuePair<string, object?>("documentId", documentId));
    }

    /// <summary>
    /// Records chunking duration metric per T106.
    /// </summary>
    public static void RecordChunkingDuration(double durationMs, string documentId)
    {
        ChunkingDuration.Record(durationMs,
            new KeyValuePair<string, object?>("documentId", documentId));
    }

    /// <summary>
    /// Records indexing duration metric per T106.
    /// </summary>
    public static void RecordIndexingDuration(double durationMs, string documentId)
    {
        IndexingDuration.Record(durationMs,
            new KeyValuePair<string, object?>("documentId", documentId));
    }
}
