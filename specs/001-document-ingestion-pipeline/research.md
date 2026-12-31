# Research: Document Ingestion Pipeline

**Date**: 2026-12-30 | **Plan**: [plan.md](./plan.md)

## Technology Decisions

### 1. Text Extraction: Azure AI Document Intelligence

**Decision**: Use Azure AI Document Intelligence (formerly Form Recognizer) with prebuilt-read model

**Rationale**:
- Native support for PDF and DOCX formats
- Preserves reading order and document structure
- Handles complex layouts (tables, columns, headers/footers)
- Managed service with Managed Identity support
- Returns structured output with page/paragraph/line hierarchy

**Alternatives Considered**:
- **Apache Tika**: Open source, but requires self-hosting and maintenance
- **Azure Cognitive Services Computer Vision OCR**: Limited to images, not suitable for DOCX
- **iTextSharp/PdfPig**: .NET libraries, but require more code and lack Word support

**SDK**: `Azure.AI.DocumentIntelligence` NuGet package

### 2. Embedding Model: Azure OpenAI text-embedding-3-small

**Decision**: Use text-embedding-3-small (1536 dimensions) via Azure OpenAI

**Rationale**:
- Best balance of quality and cost for document search
- 1536 dimensions optimal for HNSW in Azure AI Search
- 8191 token context window (sufficient for 500-token chunks)
- Native Azure integration with Managed Identity

**Alternatives Considered**:
- **text-embedding-3-large**: Higher quality but 3x cost, overkill for internal docs
- **text-embedding-ada-002**: Legacy model, being deprecated
- **Cohere Embed**: Third-party, violates constitution principle II

**Configuration**:
- Model: `text-embedding-3-small`
- Dimensions: 1536 (default)
- Batch size: 16 chunks per request (API limit)

### 3. Vector Search: Azure AI Search with HNSW

**Decision**: Azure AI Search with HNSW algorithm and security filtering

**Rationale**:
- Native vector search with HNSW algorithm
- Security trimming via OData filters on allowedRoles
- Hybrid search capability (vector + keyword)
- Alias support for zero-downtime reindexing
- Managed Identity authentication

**Index Configuration**:
- Vector algorithm: HNSW
- Metric: Cosine similarity
- efConstruction: 400 (build quality)
- efSearch: 500 (query quality)
- m: 4 (connections per node)

**Alternatives Considered**:
- **Azure Cosmos DB for MongoDB vCore**: Requires separate service, less search features
- **Pinecone/Weaviate**: Third-party, violates constitution
- **Elasticsearch**: Self-managed, operational overhead

### 4. Content Safety: Azure AI Content Safety Prompt Shields

**Decision**: Use Prompt Shields API for injection detection + PII detection for redaction

**Rationale**:
- Purpose-built for prompt injection detection
- Integrates with Azure AI Content Safety service
- Returns severity scores for granular handling
- PII detection identifies sensitive data categories
- Both accessible via same service endpoint

**Flow**:
1. Extract text from document
2. Detect PII entities (names, SSN, emails, etc.)
3. Redact PII with category placeholders: `[PERSON_NAME]`, `[SSN]`, etc.
4. Scan redacted text through Prompt Shields
5. Reject if jailbreak/injection detected

**Alternatives Considered**:
- **Custom regex patterns**: Not comprehensive, easy to bypass
- **LLM-based detection**: Expensive, latency concerns, recursive injection risk
- **Microsoft Presidio**: Open source but requires self-hosting

### 5. Recursive Chunking Strategy

**Decision**: Recursive character text splitting with semantic boundaries

**Rationale**:
- Respects document structure (paragraphs, sentences)
- 500 tokens per chunk optimal for embedding quality
- 10% overlap (50 tokens) preserves context across chunks
- Recursive approach handles varying document structures

**Algorithm**:
```
1. Split by double newline (paragraphs)
2. If chunk > 500 tokens, split by single newline
3. If still > 500 tokens, split by sentence (. ! ?)
4. If still > 500 tokens, split by space (words)
5. Apply 50-token overlap between adjacent chunks
```

**Token Counting**: Use `Microsoft.ML.Tokenizers` with cl100k_base (same as text-embedding-3-small)

**Alternatives Considered**:
- **Fixed character split**: Breaks mid-word/sentence, poor quality
- **Semantic chunking (LLM)**: Expensive, slow, overkill for documents
- **LangChain splitters**: Python-only, not .NET native

### 6. Asynchronous Processing: Azure Durable Functions

**Decision**: Durable Functions isolated worker with fan-out/fan-in pattern

**Rationale**:
- Native support for long-running orchestrations
- Built-in retry policies with exponential backoff
- Checkpoint/replay for fault tolerance
- Fan-out/fan-in pattern for parallel embeddings
- Isolated worker model for .NET 10 compatibility

**Orchestration Pattern**:
```csharp
[Function(nameof(DocumentProcessingOrchestration))]
public async Task<ProcessingResult> Run(
    [OrchestrationTrigger] TaskOrchestrationContext context)
{
    var input = context.GetInput<DocumentInput>();

    // Sequential activities
    var text = await context.CallActivityAsync<string>("ExtractText", input.BlobUri);
    var piiResult = await context.CallActivityAsync<PiiResult>("DetectPii", text);
    var redactedText = await context.CallActivityAsync<string>("RedactPii", piiResult);
    var safetyResult = await context.CallActivityAsync<SafetyResult>("ScanContentSafety", redactedText);

    if (!safetyResult.IsSafe)
        return ProcessingResult.Rejected(safetyResult.Reason);

    var chunks = await context.CallActivityAsync<List<TextChunk>>("ChunkText", redactedText);

    // Fan-out: parallel embedding
    var embeddingTasks = chunks.Select(c =>
        context.CallActivityAsync<EmbeddedChunk>("GenerateEmbedding", c));
    var embeddedChunks = await Task.WhenAll(embeddingTasks);

    // Fan-in: batch index
    await context.CallActivityAsync("IndexChunks", embeddedChunks);
    await context.CallActivityAsync("InvalidateCache", input.DocumentId);

    return ProcessingResult.Success(chunks.Count);
}
```

**Alternatives Considered**:
- **Azure Service Bus + Functions**: Manual orchestration, no built-in checkpointing
- **Azure Logic Apps**: Limited .NET integration, visual designer overhead
- **Temporal.io**: Third-party, requires self-hosting

### 7. Real-time Notifications: Azure SignalR Service

**Decision**: Azure SignalR Service (Serverless mode) for live status updates

**Rationale**:
- Serverless mode integrates with Azure Functions
- Scales automatically with connection count
- Supports authenticated connections via Entra ID
- Output binding simplifies notification code

**Integration**:
```csharp
[Function("NotifyStatus")]
[SignalROutput(HubName = "documentProcessing")]
public SignalRMessageAction NotifyStatus(
    [ActivityTrigger] StatusUpdate update)
{
    return new SignalRMessageAction("statusUpdate")
    {
        UserId = update.UserId,
        Arguments = new object[] { update }
    };
}
```

**Alternatives Considered**:
- **Polling**: Increases load, delays up to polling interval
- **WebSockets (self-managed)**: Operational overhead, scaling complexity
- **Azure Web PubSub**: Similar but SignalR has better .NET SDK

### 8. Cache Invalidation: Azure Managed Redis

**Decision**: Redis PUBLISH/DELETE pattern for cache invalidation

**Rationale**:
- Already required by constitution for semantic caching
- PUBLISH notifies subscribers of invalidation
- DELETE removes specific cache entries
- Pattern matching with KEYS for documentId-based invalidation

**Invalidation Strategy**:
```csharp
// On document update/delete
await redis.PublishAsync("cache:invalidate", documentId);
await redis.KeyDeleteAsync($"search:*:{documentId}:*");
```

**Alternatives Considered**:
- **Cache-aside with TTL only**: Stale data until TTL expires
- **Azure Cache for Redis Enterprise**: Higher cost, features not needed

### 9. Idempotency: Content Hash with Table Storage

**Decision**: SHA-256 content hash stored in Azure Table Storage

**Rationale**:
- Table Storage is low-cost, serverless, integrated with Functions
- SHA-256 is fast and collision-resistant
- Partition key: first 2 chars of hash (distribution)
- Row key: full hash (lookup)

**Schema**:
```csharp
public class IdempotencyEntity : ITableEntity
{
    public string PartitionKey { get; set; } // Hash[0..2]
    public string RowKey { get; set; }        // Full SHA-256 hash
    public string DocumentId { get; set; }
    public string[] ChunkIds { get; set; }
    public string IndexVersion { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
    public string JobId { get; set; }
}
```

**Alternatives Considered**:
- **Cosmos DB**: Higher cost, features not needed
- **Blob metadata**: Limited query capability
- **SQL Database**: Overkill for simple key-value lookup

### 10. Index Versioning: Alias Swap Strategy

**Decision**: Azure AI Search index aliases for zero-downtime reindexing

**Rationale**:
- Index aliases are atomic pointer swaps
- No downtime during reindex operations
- Rollback by swapping alias back
- Supports A/B testing of index configurations

**Workflow**:
1. Query current alias target: `documents` → `documents-v1`
2. Create new index: `documents-v2`
3. Reindex all documents to v2
4. Validate v2 search quality
5. Swap alias: `documents` → `documents-v2`
6. Delete v1 after grace period

**Alternatives Considered**:
- **In-place reindex**: Downtime during schema changes
- **Blue-green indexes**: Same concept, alias is simpler

### 11. Observability: OpenTelemetry to Application Insights

**Decision**: OpenTelemetry SDK with Azure Monitor exporter

**Rationale**:
- Vendor-neutral instrumentation
- Native Azure Monitor integration
- Distributed tracing across all activities
- Custom metrics for document processing

**Configuration**:
```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddSource("DocumentIngestion")
        .AddAzureFunctionsInstrumentation()
        .AddHttpClientInstrumentation()
        .AddAzureMonitorTraceExporter(options =>
            options.ConnectionString = config["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
    .WithMetrics(metrics => metrics
        .AddMeter("DocumentIngestion")
        .AddAzureMonitorMetricExporter());
```

**Custom Metrics**:
- `document.processing.duration` (histogram)
- `document.chunk.count` (counter)
- `document.safety.rejected` (counter)
- `embedding.batch.size` (histogram)

### 12. Private Endpoints Architecture

**Decision**: VNet with private endpoints for all services

**Services Requiring Private Endpoints**:
- Azure Blob Storage
- Azure AI Document Intelligence
- Azure OpenAI
- Azure AI Content Safety
- Azure AI Search
- Azure SignalR Service
- Azure Managed Redis
- Azure Table Storage

**Network Design**:
```
VNet: 10.0.0.0/16
├── Subnet: functions (10.0.1.0/24) - Function App VNet Integration
├── Subnet: private-endpoints (10.0.2.0/24) - All private endpoints
└── Private DNS Zones:
    ├── privatelink.blob.core.windows.net
    ├── privatelink.table.core.windows.net
    ├── privatelink.cognitiveservices.azure.com
    ├── privatelink.openai.azure.com
    ├── privatelink.search.windows.net
    ├── privatelink.signalr.azure.com
    └── privatelink.redis.cache.windows.net
```

## Open Questions Resolved

| Question | Resolution |
|----------|------------|
| Which embedding model? | text-embedding-3-small (1536 dims) |
| How to detect prompt injection? | Azure AI Content Safety Prompt Shields |
| How to handle PII? | Detect → Redact with placeholders → Index |
| Token counting library? | Microsoft.ML.Tokenizers (cl100k_base) |
| Job state storage? | Azure Table Storage (low cost, serverless) |
| Index alias support? | Native Azure AI Search feature |

## References

- [Azure AI Document Intelligence](https://learn.microsoft.com/azure/ai-services/document-intelligence/)
- [Azure OpenAI Embeddings](https://learn.microsoft.com/azure/ai-services/openai/concepts/models#embeddings)
- [Azure AI Search Vector Search](https://learn.microsoft.com/azure/search/vector-search-overview)
- [Azure AI Content Safety Prompt Shields](https://learn.microsoft.com/azure/ai-services/content-safety/concepts/jailbreak-detection)
- [Durable Functions Fan-out/Fan-in](https://learn.microsoft.com/azure/azure-functions/durable/durable-functions-cloud-backup)
- [Azure SignalR Service Serverless](https://learn.microsoft.com/azure/azure-signalr/signalr-concept-serverless-development-config)
