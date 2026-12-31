# Implementation Plan: Document Ingestion Pipeline

**Branch**: `001-document-ingestion-pipeline` | **Date**: 2026-12-30 | **Spec**: [spec.md](./spec.md)

## Summary

Build an asynchronous document ingestion pipeline that processes PDF and Word files uploaded to Azure Blob Storage. The pipeline extracts text using Azure AI Document Intelligence, detects PII for redaction, scans for prompt injection using Azure AI Content Safety Prompt Shields, chunks text with recursive splitting (~500 tokens, 10% overlap), generates embeddings via Azure OpenAI text-embedding-3-small, and indexes chunks in Azure AI Search with HNSW vector index and role-based access filtering. Uses Azure Durable Functions (isolated worker) with fan-out/fan-in orchestration, SignalR for live status updates, OpenTelemetry for distributed tracing, and content-hash-based idempotency to prevent duplicate chunks.

## Technical Context

**Language/Version**: .NET 10 (C# 13)

**Primary Dependencies**:
- Azure Durable Functions SDK (isolated worker model)
- Azure.AI.DocumentIntelligence (text extraction)
- Azure.AI.OpenAI (embeddings - text-embedding-3-small)
- Azure.Search.Documents (indexing with HNSW)
- Azure.AI.ContentSafety (Prompt Shields + PII detection)
- Microsoft.Azure.SignalR (live status)
- Azure.Identity (DefaultAzureCredential)
- StackExchange.Redis (cache invalidation)
- OpenTelemetry.Exporter.AzureMonitor (distributed tracing)

**Storage**:
- Azure Blob Storage (document storage, trigger source)
- Azure AI Search (chunk index with vector fields)
- Azure Managed Redis (semantic cache invalidation)
- Azure Table Storage or Cosmos DB (job state, idempotency keys)

**Testing**: xUnit with Moq, Testcontainers for integration tests

**Target Platform**: Azure (Linux consumption/premium plan for Durable Functions)

**Project Type**: Serverless event-driven pipeline (Azure Functions)

**Performance Goals**:
- 100 documents/day throughput
- <60s processing for documents under 10MB
- <2s job ID response time
- <1s SignalR notification latency

**Constraints**:
- 50MB max file size
- Private endpoints for all Azure services
- Zero secrets in code (Managed Identity only)
- Idempotent processing via content hash

**Scale/Scope**:
- 100 documents/day
- ~200 chunks/document average (50MB @ 500 tokens/chunk)
- Single Azure region deployment initially

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Requirement | Compliance |
|-----------|-------------|------------|
| I. Technology Stack | .NET 10, Azure AI Search, Azure OpenAI, Azure AI Content Safety, Azure Managed Redis | ✅ All technologies align |
| II. Cloud-Native Azure | Azure-managed services only | ✅ All services are Azure PaaS |
| III. Identity & Authorization | Server-side role resolution, token validation | ✅ allowedRoles field + search filter |
| IV. Content Safety (NON-NEG) | All content through safety checks | ✅ Prompt Shields + PII detection before indexing |
| V. Secrets & Managed Identity (NON-NEG) | No secrets, Managed Identity | ✅ DefaultAzureCredential, private endpoints |
| VI. Infrastructure as Code | Bicep templates | ✅ Bicep modules planned |
| VII. CI/CD Pipeline | GitHub Actions | ✅ Workflow planned |
| VIII. Testing Requirements | xUnit for backend | ✅ xUnit with integration tests |
| IX. Semantic Caching | Cache invalidation documented | ✅ Redis invalidation on update/delete |
| X. API Security | Auth required, input validation, rate limiting | ✅ Admin auth, file validation |

**Gate Status**: ✅ PASSED - All constitution principles satisfied

## Project Structure

### Documentation (this feature)

```text
specs/001-document-ingestion-pipeline/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/           # Phase 1 output
│   ├── api-endpoints.md
│   ├── signalr-messages.md
│   └── search-index-schema.md
└── tasks.md             # Phase 2 output (/speckit-tasks)
```

### Source Code (repository root)

```text
src/
├── SSD.GenAI.DocumentIngestion/           # Azure Durable Functions project
│   ├── Functions/
│   │   ├── BlobTriggerFunction.cs         # Blob upload trigger
│   │   ├── DocumentOrchestrator.cs        # Durable orchestrator
│   │   ├── ActivityFunctions/
│   │   │   ├── ExtractTextActivity.cs     # Document Intelligence
│   │   │   ├── DetectPiiActivity.cs       # PII detection
│   │   │   ├── RedactPiiActivity.cs       # PII redaction
│   │   │   ├── ScanContentSafetyActivity.cs # Prompt Shields
│   │   │   ├── ChunkTextActivity.cs       # Recursive chunking
│   │   │   ├── GenerateEmbeddingActivity.cs # Fan-out embedding
│   │   │   ├── IndexChunksActivity.cs     # Search indexing
│   │   │   └── InvalidateCacheActivity.cs # Redis invalidation
│   │   └── HttpFunctions/
│   │       ├── JobStatusFunction.cs       # GET /api/jobs/{id}
│   │       ├── DeleteDocumentFunction.cs  # DELETE /api/documents/{id}
│   │       └── ReindexFunction.cs         # POST /api/admin/reindex
│   ├── Orchestrations/
│   │   └── DocumentProcessingOrchestration.cs
│   ├── Services/
│   │   ├── IDocumentExtractor.cs
│   │   ├── IContentSafetyService.cs
│   │   ├── IPiiDetectionService.cs
│   │   ├── ITextChunker.cs
│   │   ├── IEmbeddingService.cs
│   │   ├── ISearchIndexService.cs
│   │   ├── ICacheInvalidationService.cs
│   │   └── ISignalRNotificationService.cs
│   ├── Models/
│   │   ├── DocumentMetadata.cs
│   │   ├── ProcessingJob.cs
│   │   ├── TextChunk.cs
│   │   ├── IndexedChunk.cs
│   │   └── JobStatus.cs
│   ├── Infrastructure/
│   │   ├── IdempotencyService.cs          # Content hash tracking
│   │   ├── TelemetryConfiguration.cs      # OpenTelemetry setup
│   │   └── RetryPolicies.cs               # Transient fault handling
│   ├── Program.cs
│   ├── host.json
│   └── local.settings.json.template
│
├── SSD.GenAI.DocumentIngestion.Contracts/ # Shared DTOs/contracts
│   ├── SignalRMessages/
│   │   ├── JobStatusMessage.cs
│   │   └── JobCompletedMessage.cs
│   └── ApiContracts/
│       ├── JobStatusResponse.cs
│       └── DeleteDocumentRequest.cs
│
└── SSD.GenAI.SearchIndex/                 # Index management utilities
    ├── IndexSchemaBuilder.cs
    ├── AliasManager.cs                    # Zero-downtime alias swap
    └── IndexVersionManager.cs

tests/
├── SSD.GenAI.DocumentIngestion.Tests/
│   ├── Unit/
│   │   ├── TextChunkerTests.cs
│   │   ├── IdempotencyServiceTests.cs
│   │   └── ContentHashTests.cs
│   ├── Integration/
│   │   ├── DocumentOrchestrationTests.cs
│   │   ├── SearchIndexTests.cs
│   │   └── SignalRNotificationTests.cs
│   └── Contract/
│       └── ApiContractTests.cs

infra/
├── main.bicep                             # Main deployment
├── modules/
│   ├── functionApp.bicep
│   ├── storageAccount.bicep
│   ├── aiSearch.bicep
│   ├── openai.bicep
│   ├── contentSafety.bicep
│   ├── signalr.bicep
│   ├── redis.bicep
│   ├── applicationInsights.bicep
│   ├── privateEndpoints.bicep
│   └── managedIdentity.bicep
└── parameters/
    ├── dev.bicepparam
    ├── staging.bicepparam
    └── prod.bicepparam

.github/
└── workflows/
    ├── ci.yml                             # Build, test, security scan
    └── cd.yml                             # Deploy to environments
```

**Structure Decision**: Serverless architecture using Azure Durable Functions with isolated worker model. Separate contracts project enables sharing DTOs with potential API consumers. Search index utilities separated for reusability and zero-downtime reindexing operations.

## Complexity Tracking

No constitution violations requiring justification. All complexity is inherent to the requirements:
- Fan-out/fan-in pattern required for parallel embedding generation
- Private endpoints required by enterprise security standards
- OpenTelemetry tracing required for end-to-end observability per 60-second SLA

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           Document Ingestion Pipeline                        │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  ┌─────────────┐    ┌─────────────────────────────────────────────────┐    │
│  │ Admin UI    │───▶│ Blob Storage (documents container)              │    │
│  │ (Upload)    │    │   - Triggers BlobTriggerFunction               │    │
│  └─────────────┘    └─────────────────────────────────────────────────┘    │
│         │                              │                                    │
│         │ SignalR                      ▼                                    │
│         │              ┌───────────────────────────────────────┐           │
│         │              │   Durable Functions Orchestrator      │           │
│         │              │   (DocumentProcessingOrchestration)   │           │
│         │              └───────────────────────────────────────┘           │
│         │                              │                                    │
│         │          ┌───────────────────┼───────────────────┐               │
│         │          ▼                   ▼                   ▼               │
│         │   ┌────────────┐     ┌────────────┐     ┌────────────┐          │
│         │   │ Extract    │────▶│ PII        │────▶│ Prompt     │          │
│         │   │ Text       │     │ Detection  │     │ Shields    │          │
│         │   │ (Doc Intel)│     │ + Redact   │     │ Scan       │          │
│         │   └────────────┘     └────────────┘     └────────────┘          │
│         │                              │                                    │
│         │                              ▼                                    │
│         │                      ┌────────────┐                              │
│         │                      │ Recursive  │                              │
│         │                      │ Chunking   │                              │
│         │                      │ (500 tok)  │                              │
│         │                      └────────────┘                              │
│         │                              │                                    │
│         │          ┌───────────────────┴───────────────────┐               │
│         │          ▼           ▼           ▼           ▼                   │
│         │   ┌──────────┐┌──────────┐┌──────────┐┌──────────┐              │
│         │   │Embed [0] ││Embed [1] ││Embed [2] ││Embed [N] │  Fan-out    │
│         │   │          ││          ││          ││          │              │
│         │   └──────────┘└──────────┘└──────────┘└──────────┘              │
│         │          │           │           │           │                   │
│         │          └───────────┴───────────┴───────────┘                   │
│         │                              │ Fan-in                            │
│         │                              ▼                                    │
│         │                      ┌────────────┐     ┌────────────┐          │
│         │                      │ Index      │────▶│ Invalidate │          │
│         │                      │ Chunks     │     │ Cache      │          │
│         │                      │ (AI Search)│     │ (Redis)    │          │
│         │                      └────────────┘     └────────────┘          │
│         │                              │                                    │
│         ◀──────────────────────────────┘                                    │
│    Live Status Updates                                                      │
│                                                                             │
├─────────────────────────────────────────────────────────────────────────────┤
│  OpenTelemetry Trace (upload → indexed) ───▶ Application Insights          │
└─────────────────────────────────────────────────────────────────────────────┘
```

## Key Design Decisions

### 1. Idempotent Processing via Content Hash

Each document gets a SHA-256 hash of its content. Before processing:
1. Check if hash exists in idempotency store
2. If exists and chunks indexed → skip processing, return existing jobId
3. If exists but incomplete → resume from last checkpoint
4. If new → process and store hash with chunk IDs

```csharp
public record IdempotencyRecord(
    string ContentHash,
    string DocumentId,
    string[] ChunkIds,
    DateTimeOffset ProcessedAt,
    string IndexVersion);
```

### 2. Index Versioning with Alias Swap

Zero-downtime reindexing strategy:
1. Current production index: `documents-v1` → alias `documents`
2. Create new index: `documents-v2` with updated schema
3. Reindex all documents to v2
4. Atomic alias swap: `documents` → `documents-v2`
5. Delete old index after validation

### 3. Fan-Out/Fan-In for Embeddings

Durable Functions orchestration pattern with progress tracking:
```csharp
// Fan-out: parallel embedding generation with progress notifications
var embeddingTasks = chunks.Select((chunk, index) =>
    context.CallActivityAsync<EmbeddedChunk>("GenerateEmbedding",
        new EmbeddingInput(chunk, index, chunks.Count)));
var embeddedChunks = await Task.WhenAll(embeddingTasks);

// Fan-in: batch index all chunks
await context.CallActivityAsync("IndexChunks", embeddedChunks);
```

Each embedding activity sends an `embeddingProgress` SignalR message with `chunksProcessed` and `totalChunks` for real-time progress visibility during the longest processing phase.

### 4. OpenTelemetry Distributed Tracing

Single trace spans entire document lifecycle:
- TraceId propagated through all activities
- Parent span: `document-ingestion`
- Child spans: `extract-text`, `pii-detection`, `content-safety`, `chunking`, `embedding-batch`, `indexing`
- Custom attributes: `document.id`, `document.size`, `chunk.count`, `processing.duration`

### 5. Private Endpoints Architecture

All Azure services accessed via private endpoints:
- VNet with dedicated subnet for private endpoints
- Private DNS zones for each service
- Function App with VNet integration
- No public endpoints exposed

## Referenced Artifacts

- [research.md](./research.md) - Technology research and decisions
- [data-model.md](./data-model.md) - Entity definitions and relationships
- [contracts/api-endpoints.md](./contracts/api-endpoints.md) - HTTP API specifications
- [contracts/signalr-messages.md](./contracts/signalr-messages.md) - Real-time message contracts
- [contracts/search-index-schema.md](./contracts/search-index-schema.md) - Azure AI Search index definition
- [quickstart.md](./quickstart.md) - Validation and testing guide
